MOONPETAL VALLEY - GOI DONG BO UI HIGH-FANTASY CO DIEN
======================================================

Noi dung goi:
- 28 sprite UI High-Fantasy Co Dien do phan giai cao (chuan 9-slice, vien vang dong cham khac, giay da co, nen cham dem) trong payload/Assets/Art/Sprites/UI/
- 3 tep kien truc UI moi:
  + Assets/Scripts/UI/MoonpetalUITheme.cs (ScriptableObject trung tam)
  + Assets/Scripts/UI/MoonpetalUIStyler.cs (He thong ap skin thong nhat)
  + Assets/Editor/AutoBuilder_UIUnified.cs (Cong cu Unity Editor tu dong cat 9-slice, tao Theme va dong bo GameRoot + tat ca Scene, giu nguyen Bang Debug F1)
- 22 tep C# UI runtime da duoc dong bo 100% (loai bo toan bo khoi mau phang tu che va bo hack LateUpdate cua Chapter2EndingUIStyler).
- UI_Preview_Sheet.png: Bang xem truoc toan bo 28 sprite UI moi.

Cach cai dat (3 buoc):
1. Giai nen toan bo file ZIP nay vao thu muc goc du an Unity (vi du: E:\UnityPrj\Moonpetal Valley).
2. Mo Terminal / PowerShell tai thu muc goc du an va chay:
       python deploy_ui_overhaul.py
   (Script tu dong sao luu toan bo tep cu vao _deploy_backup/UI_Overhaul_<ngay_gio>/ truoc khi ghi de).
3. Mo Unity 6.6 -> cho compile xong -> chon menu:
   - Moonpetal -> UI Overhaul -> 1. Build & Sync Unified High-Fantasy UI
   - Moonpetal -> UI Overhaul -> 2. Validate Unified UI
