#!/usr/bin/env python3
"""Build everything: the plugin, the package (checked by the validator) and the release zip; optionally install it.

Usage (Windows: "py tools\\make.py ..."; elsewhere "python3 tools/make.py ..."):
    make.py                 plugin + package + validator (release/BDArmoryLite-<version>.zip)
    make.py --deploy        ...and install into the KSP folder in config.local.json

config.local.json (next to this repository's README; not committed; copy config.example.json):
    { "kspRoot": "C:/Path/To/Kerbal Space Program", "inputsDir": "" }
"inputsDir": the folder holding the upstream inputs (BDArmory-1.13.1, North_Kerbin_Dynamic_Renewed-0.1.1,
BDArmory-Extended-1.5.3); empty: the folder holding this repository.

Needs: Python 3 and the .NET SDK (8 or newer).
"""
import argparse, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def run(args):
    print('>', ' '.join(str(a) for a in args), flush=True)
    r = subprocess.run([str(a) for a in args], cwd=ROOT)
    if r.returncode != 0:
        sys.exit(f'Step failed (exit code {r.returncode}).')


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--deploy', action='store_true')
    a = p.parse_args()
    py = sys.executable
    run([py, ROOT / 'tools' / 'build.py'])
    run([py, '-I', ROOT / 'tools' / 'package.py'])
    run([py, '-I', ROOT / 'tools' / 'validate.py'])
    if a.deploy:   # (after the validator: only a package that passed is installed)
        run([py, '-I', ROOT / 'tools' / 'package.py', '--deploy-only'])


if __name__ == '__main__':
    main()
