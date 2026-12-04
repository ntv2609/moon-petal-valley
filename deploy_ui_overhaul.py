#!/usr/bin/env python3
"""
Moonpetal Valley - High-Fantasy Classic Unified UI Overhaul Installer
Chay tai thu muc goc du an Unity (noi co thu muc Assets/):
    python deploy_ui_overhaul.py
"""
import datetime
import os
import shutil
import sys


def main():
    script_dir = os.path.dirname(os.path.abspath(__file__))
    payload_dir = os.path.join(script_dir, "payload")
    project_root = os.getcwd()

    if not os.path.isdir(os.path.join(project_root, "Assets")):
        # Fall back to parent if unzipped into a subfolder inside project root
        parent_root = os.path.dirname(script_dir)
        if os.path.isdir(os.path.join(parent_root, "Assets")):
            project_root = parent_root
        else:
            print("[LOI] Khong tim thay thu muc Assets/ tai:", project_root)
            print("Hay giai nen goi nay vao thu muc goc du an Unity (E:\\UnityPrj\\Moonpetal Valley) roi chay lai:")
            print("    python deploy_ui_overhaul.py")
            sys.exit(1)

    if not os.path.isdir(payload_dir):
        print("[LOI] Khong tim thay thu muc payload/ ben canh deploy_ui_overhaul.py")
        sys.exit(1)

    stamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
    backup_root = os.path.join(project_root, "_deploy_backup", f"UI_Overhaul_{stamp}")

    copied = 0
    backed_up = 0

    for root, _, files in os.walk(payload_dir):
        for fn in sorted(files):
            src = os.path.join(root, fn)
            rel = os.path.relpath(src, payload_dir)
            dst = os.path.join(project_root, rel)

            if os.path.exists(dst):
                bak = os.path.join(backup_root, rel)
                os.makedirs(os.path.dirname(bak), exist_ok=True)
                shutil.copy2(dst, bak)
                backed_up += 1

            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copy2(src, dst)
            copied += 1

    print("=" * 64)
    print("MOONPETAL VALLEY - HIGH-FANTASY UI OVERHAUL DA CAI DAT XONG!")
    print("=" * 64)
    print(f"  Thu muc du an : {project_root}")
    print(f"  So tep da ghi : {copied} tep (28 sprite UI PNG + 25 tep C#)")
    print(f"  Ban sao luu   : {backup_root} ({backed_up} tep cu)")
    print()
    print("BUOC TIEP THEO TRONG UNITY 6.6:")
    print("  1. Mo lai Unity, cho bien dich xong (0 loi, 0 canh bao).")
    print("  2. Tren thanh menu, bam: Moonpetal -> UI Overhaul -> 1. Build & Sync Unified High-Fantasy UI")
    print("  3. Sau do bam:           Moonpetal -> UI Overhaul -> 2. Validate Unified UI")
    print("=" * 64)


if __name__ == "__main__":
    main()
