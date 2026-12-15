using System;
using System.Collections.Generic;
using UnityEngine;

using BDArmory.Bullets;
using BDArmory.Damage;
using BDArmory.Weapons;

namespace BDArmory.Armor
{
    /// <summary>
    /// BDArmory Lite 2.5.0: armour levels and penetration.
    /// Every part has an armour level, 1 (unarmoured) to 5 (HitpointTracker.armourLevel). Every weapon has a penetration
    /// level, 2 to 5 (ModulePenetration, or worked out from the weapon when a part has none). A weapon can't damage a part
    /// whose armour level is above its penetration level: no hit point damage, no armour loss, from hits or blasts alike.
    ///
    /// How the level reaches the damage code: whoever applies a weapon's damage runs inside a Scope with its level
    /// (bullets, rockets, lasers, warheads; an explosion keeps the level it was created under). The central damage functions
    /// (PartExtensions.AddDamage, AddBallisticDamage, AddExplosiveDamage, ReduceArmor, AddInstagibDamage) ask Blocks().
    /// Damage with no weapon behind it (fires, ammo cook-offs, heat) runs with Current = 0, which nothing blocks.
    /// Other mods (Far Future Weaponry) use Penetrates(level, part) and Scope by reflection: keep their signatures.
    /// </summary>
    public static class Penetration
    {
        public const int MinLevel = 2, MaxLevel = 5, MaxArmour = 5;

        /// <summary>The penetration level of the weapon whose damage is being applied now; 0 = none (blocks nothing).</summary>
        public static int Current { get; private set; }

        public struct LevelScope : IDisposable
        {
            readonly int previous;
            public LevelScope(int level) { previous = Current; Current = level; }
            public void Dispose() { Current = previous; }
        }

        /// <summary>Apply damage as a weapon of this penetration level until disposed (0: no weapon). Nests.</summary>
        public static LevelScope Scope(int level) => new LevelScope(level);

        /// <summary>For reflection callers: set the level and get back the one to restore.</summary>
        public static int Push(int level) { int previous = Current; Current = level; return previous; }
        public static void Pop(int previous) { Current = previous; }

        /// <summary>A part's armour level, 1-5 (1 for parts without hit points, Kerbals included).</summary>
        public static int ArmourOf(Part p)
        {
            if (p == null) return 1;
            var hp = p.GetComponent<HitpointTracker>();
            return hp != null ? hp.ArmourLevel : 1;
        }

        /// <summary>Whether a weapon of this penetration level can damage the part (level 0: always).</summary>
        public static bool Penetrates(int level, Part p) => level <= 0 || level >= ArmourOf(p);

        /// <summary>Whether the damage being applied now must skip this part.</summary>
        public static bool Blocks(Part p) => Current > 0 && Current < ArmourOf(p);

        static readonly Dictionary<int, int> cache = new Dictionary<int, int>();
        static bool hooked;

        /// <summary>The penetration level of the weapon on this part (0 for no part): its ModulePenetration, otherwise worked
        /// out from the weapon the same way the shipped table was (guns by calibre, lasers by damage, warheads by size).</summary>
        public static int LevelOf(Part p)
        {
            if (p == null) return 0;
            if (!hooked) { hooked = true; GameEvents.onGameSceneLoadRequested.Add(_ => cache.Clear()); }
            int id = p.GetInstanceID();
            if (cache.TryGetValue(id, out int level)) return level;
            var m = p.FindModuleImplementing<ModulePenetration>();
            level = m != null && m.level > 0 ? Clamp(m.level) : Derive(p);
            cache[id] = level;
            return level;
        }

        static int Clamp(int level) => Mathf.Clamp(level, MinLevel, MaxLevel);

        /// <summary>The rules behind "BDArmory Lite Penetration Levels.md", for weapons that don't name a level.</summary>
        public static int Derive(Part p)
        {
            if (p.FindModuleImplementing<BDModuleNuke>() != null) return 5;
            var w = p.FindModuleImplementing<ModuleWeapon>();
            if (w != null)
            {
                string type = (w.weaponType ?? "").ToLowerInvariant();
                if (type == "laser") return w.laserDamage <= 100 ? 2 : w.laserDamage <= 1500 ? 3 : w.laserDamage <= 5000 ? 4 : 5;
                if (type == "rocket") return 3;
                float caliber = w.caliber;
                var bullets = BulletInfo.bullets;
                if (bullets != null && !string.IsNullOrEmpty(w.bulletType))
                {
                    var info = bullets[w.bulletType.Split(';')[0].Trim()];
                    if (info != null && info.caliber > 0) caliber = info.caliber;
                }
                return caliber <= 20 ? 2 : caliber <= 40 ? 3 : caliber <= 110 ? 4 : 5;
            }
            var warhead = p.FindModuleImplementing<BDExplosivePart>();
            if (warhead != null)
            {
                float kg = warhead.tntMass;
                return kg < 1 ? 2 : kg < 50 ? 3 : kg < 300 ? 4 : 5; // under 1 kg: EMP and trigger charges
            }
            return MinLevel;
        }
    }

    /// <summary>A weapon part's penetration level (BDArmory Lite's MMPatches/PenetrationLevels.cfg sets one on every weapon).</summary>
    public class ModulePenetration : PartModule
    {
        [KSPField(guiActive = false, guiActiveEditor = true, guiName = "Penetration level")]
        public int level = 0;

        public override void OnStart(StartState state)
        {
            if (level <= 0) level = Penetration.Derive(part);
            level = Mathf.Clamp(level, Penetration.MinLevel, Penetration.MaxLevel);
        }

        public override string GetInfo()
        {
            int l = level > 0 ? Mathf.Clamp(level, Penetration.MinLevel, Penetration.MaxLevel) : Penetration.MinLevel;
            return $"<b>Penetration level:</b> {l}\nDamages parts with armour level {l} or lower.";
        }

        public override string GetModuleDisplayName() => "Penetration";
    }
}
