#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
run_full_e2e_test.py — Chay Static Audit toan bo du an tu dong qua Unity CLI (khi Unity dang dong).
De chay ca PlayMode E2E (co hinh anh & chup 15 anh man hinh), hay mo Unity va bam:
    Moonpetal Valley -> Tests -> 3. Run ALL (Static Audit + Full Game E2E Playtest A-Z)
"""
import glob
import os
import subprocess
import sys

PROJECT_ROOT = r"E:\UnityPrj\Moonpetal Valley"


def find_unity_exe():
    candidates = [
        r"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe",
    ]
    candidates.extend(sorted(glob.glob(r"C:\Program Files\Unity\Hub\Editor\6000.*\Editor\Unity.exe"), reverse=True))
    for p in candidates:
        if os.path.isfile(p):
            return p
    return None


def main():
    unity = find_unity_exe()
    if not unity:
        print("[ERROR] Khong tim thay Unity.exe trong C:\\Program Files\\Unity\\Hub\\Editor\\")
        sys.exit(1)

    log_path = os.path.join(PROJECT_ROOT, "_test_reports", "unity_cli_audit.log")
    os.makedirs(os.path.dirname(log_path), exist_ok=True)

    cmd = [
        unity,
        "-batchmode",
        "-nographics",
        "-projectPath", PROJECT_ROOT,
        "-executeMethod", "MoonpetalValley.Editor.FullGameE2EPlaytestLauncher.RunStaticAuditFromCLI",
        "-logFile", log_path,
        "-quit",
    ]
    print("Dang chay Unity Static Audit CLI...")
    print("  Unity:", unity)
    res = subprocess.run(cmd)
    report_path = os.path.join(PROJECT_ROOT, "_test_reports", "static_audit_report.md")
    if os.path.isfile(report_path):
        print("\n" + "=" * 64)
        with open(report_path, "r", encoding="utf-8", errors="replace") as f:
            print(f.read())
        print("=" * 64)
    else:
        print(f"[WARN] Chua thay bao cao (ma thoat {res.returncode}). Hay kiem tra Unity co dang mo khong, hoac xem log: {log_path}")
    sys.exit(res.returncode)


if __name__ == "__main__":
    main()
