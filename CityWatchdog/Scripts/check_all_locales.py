# <copyright file="check_all_locales.py" company="River-Mochi">
# Copyright (c) 2026 River-Mochi. All rights reserved.
# Licensed under the MIT License. You may not use this file except in compliance with this License.
# See LICENSE file in the project root for full license information.
# This notice and the MIT License notice must be kept with
# all copies or substantial portions of this code.
# ================= </copyright> ======================

# File: src/Scripts/check_all_locales.py
# Version: 0.3.0
# Purpose:
#   Run both localization checkers:
#   - check_locales.py   for C# Locale*.cs files
#   - check_lang_json.py for JSON lang/*.json files
#     (skipped when the project ships no JSON lang folder)
#
# Works fine from Git Bash because it is just Python running Python.

import argparse
import subprocess
import sys
from pathlib import Path


SKIP_DIRS = {
    ".git", ".vs", ".idea", "bin", "obj", "node_modules", "build",
}


def _repo_root(script_dir: Path) -> Path:
    """Nearest ancestor that looks like the repository root."""
    for candidate in [script_dir, *script_dir.parents]:
        if (candidate / ".git").exists():
            return candidate
    return script_dir.parent


def has_json_lang_dir(script_dir: Path, baseline: str = "en-US.json") -> bool:
    """Whether this project ships JSON translations at all.

    Mods in this family come in two shapes: some keep translations in JSON
    under lang/, others only in C# Locale*.cs files. Without this check the
    JSON checker reports a hard failure on the C#-only mods, which hides the
    result of the C# check that did run.
    """
    repo_root = _repo_root(script_dir)

    for candidate in (repo_root / "src" / "lang", repo_root / "lang"):
        if (candidate / baseline).is_file():
            return True

    for path in repo_root.rglob(baseline):
        if not any(part in SKIP_DIRS for part in path.parts):
            return True

    return False


def run_check(label: str, script_path: Path, extra_args: list[str]) -> int:
    print("\n" + "=" * 60)
    print(label)
    print("=" * 60)

    cmd = [sys.executable, str(script_path), *extra_args]
    result = subprocess.run(cmd)
    return result.returncode


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument(
        "--verbose",
        action="store_true",
        help="Pass --verbose to both checkers",
    )
    ap.add_argument(
        "--fix-bom",
        action="store_true",
        help="Pass --fix-bom to check_lang_json.py",
    )
    args = ap.parse_args()

    script_dir = Path(__file__).resolve().parent

    locales_script = script_dir / "check_locales.py"
    json_script = script_dir / "check_lang_json.py"

    if not locales_script.exists():
        print(f"ERROR: Missing script: {locales_script}")
        return 2

    if not json_script.exists():
        print(f"ERROR: Missing script: {json_script}")
        return 2

    locale_args: list[str] = []
    json_args: list[str] = []

    if args.verbose:
        locale_args.append("--verbose")
        json_args.append("--verbose")

    if args.fix_bom:
        json_args.append("--fix-bom")

    rc_locales = run_check("C# locale check", locales_script, locale_args)
    if has_json_lang_dir(script_dir):
        rc_json = run_check("JSON lang check", json_script, json_args)
    else:
        print()
        print("=" * 60)
        print("JSON lang check")
        print("=" * 60)
        print("SKIPPED: this project has no JSON lang folder (C# locales only).")
        rc_json = 0

    overall_rc = max(rc_locales, rc_json)

    print("\n" + "=" * 60)
    if overall_rc == 0:
        print("ALL Localization checks GOOD")
    elif overall_rc == 1:
        print("Localization checks FOUND PROBLEMS")
    else:
        print("Localization checks FAILED TO RUN")
    print("=" * 60)

    return overall_rc


if __name__ == "__main__":
    raise SystemExit(main())
