#!/usr/bin/env python3
"""Build the BDArmory Lite plugin (src/BDArmory.csproj).

Usage (Windows: "py tools\\build.py"; elsewhere "python3 tools/build.py") [extra dotnet build arguments]
Output: build/BDArmory.dll

KSP's Managed folder: KSP_ROOT or config.local.json "kspRoot" (a KSP 1.12.5 folder containing KSP_x64_Data/Managed),
or KSPManaged (the Managed folder itself); with none of them, the csproj's default (../Managed-.../Managed, next to the
repository, as on the Linux machine).
"""
import os, shutil, subprocess, sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import localconfig

ROOT = Path(__file__).resolve().parents[1]


def ksp_managed():
    if os.environ.get('KSPManaged'):
        return Path(os.environ['KSPManaged'])
    ksp = os.environ.get('KSP_ROOT') or localconfig.load(required=False).get('kspRoot')
    if not ksp:
        return None
    managed = Path(ksp).expanduser() / 'KSP_x64_Data' / 'Managed'
    if not (managed / 'Assembly-CSharp.dll').exists():
        sys.exit(f'KSP assemblies not found in {managed}')
    return managed


def dotnet():
    home = Path.home() / '.dotnet' / ('dotnet.exe' if os.name == 'nt' else 'dotnet')
    return os.environ.get('DOTNET') or (str(home) if home.exists() else (shutil.which('dotnet') or sys.exit('The .NET SDK (dotnet) was not found.')))


def main():
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_NOLOGO='1')
    args = [dotnet(), 'build', str(ROOT / 'src' / 'BDArmory.csproj'), '-c', 'Release', '-o', str(ROOT / 'build'),
            '-v', 'q', '-nologo', '-clp:NoSummary']
    managed = ksp_managed()
    if managed:
        args.append(f'-p:KSPManaged={managed}')
    r = subprocess.run(args + sys.argv[1:], cwd=ROOT, env=env)
    if r.returncode != 0:
        sys.exit(f'Build failed (exit code {r.returncode}).')
    print('Built build/BDArmory.dll.')


if __name__ == '__main__':
    main()
