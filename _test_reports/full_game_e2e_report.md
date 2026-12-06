# Moonpetal Valley — Bao Cao Kiem Thu Tu Dong E2E (Ch1 -> Ch5 Ending)

- **Thoi diem:** 2026-12-06 00:26:42
- **Tong thoi gian chay:** 79.5s
- **Ket qua:** 13/16 PASS
- **Tong Runtime Error / Exception bat duoc:** 0

## 1. Bang Ket Qua Tung Moc (16 Buoc)
| Ma | Noi dung | Ket qua | Thoi gian | Chi tiet | Anh chup |
|---|---|---|---|---|---|
| S01 | Khoi tao GameRoot & He thong loi | PASS | 0.0s | Tat ca core singleton & F1 Debug hoat dong day du. |  |
| S02 | Chuong 1 (MoonpetalValley_MVP + Ngu Qua Ngay) | PASS | 3.9s | Ch1 Village OK, ngu qua ngay 1 -> 2. | screenshots/01_ch1_village.png |
| S03 | Chuong 2 (Riverbank_Chapter2 & Cau/Den) | PASS | 2.3s | Riverbank_Chapter2 tai thanh cong, Spawn_EastCamp OK. | screenshots/02_ch2_riverbank.png |
| S04 | Chuong 2 (WestSwamp_Chapter2 & Dam Lay) | PASS | 2.1s | WestSwamp_Chapter2 tai thanh cong, Spawn_SwampEntrance OK. | screenshots/03_ch2_westswamp.png |
| S05 | Chuong 3 (Cho Dem + 7 Ky Vat + Canh Hoa Gan Ket) | PASS | 2.2s | Ch3 hoan tat (7 Ky Vat + Canh Hoa Gan Ket). | screenshots/04_ch3_complete.png |
| S06 | Chuong 4 (NorthForest_Chapter4 & Lo Ren Bac) | PASS | 2.7s | NorthForest_Chapter4 & Lo Ren Bac mo/dong on dinh. | screenshots/05_ch4_camp_forge.png |
| S07 | Chuong 4 (Hanh Lang Guong & Bai Cay Hoa Da) | PASS | 1.2s | Hanh Lang Guong & Bai Cay Hoa Da hoat dong chuan. | screenshots/06_ch4_corridor_clearing.png |
| S08 | Chuong 4 (Scene Hoi Uc 10 Dem - Flashback_TenNights) | PASS | 2.3s | Scene Flashback_TenNights tai & hien thi 0 loi. | screenshots/07_ch4_flashback.png |
| S09 | Chuong 4 Hoan Tat (Canh Hoa Ky Uc & Cong Dinh Suong) | **FAIL** | 2.1s | Thieu item_petal_of_memory sau khi xong Ch4 | screenshots/08_ch4_complete.png |
| S10 | Chuong 5 (MistPeak_Chapter5 & Lua Trai Trung Tam) | PASS | 2.6s | MistPeak_Chapter5 lua trai dung sprite ch4_camp_firepit & o vi tri trung tam. | screenshots/09_ch5_campfire.png |
| S11 | Chuong 5 (Ngu Canh Lua Trai -> Qua Ngay & Hoi 100%) | PASS | 2.5s | Ngu canh lua trai Ch5 qua ngay 2 -> 3 & hoi 100% Mau/The Luc. | screenshots/10_ch5_after_sleep.png |
| S12 | Chuong 5 (Boss Mist Warden P1, Dong Minh & Reset) | PASS | 1.2s | Boss Mist Warden & ResetBossRoomOnDefeat hoat dong sach. | screenshots/11_ch5_boss_ready.png |
| S13 | Chuong 5 (Boss Phase 2 -> Phase 3 Quy Goi) | **FAIL** | 1.9s | BeginPhase2() khong kich hoat IsPhase2Active | screenshots/12_ch5_boss_phase2.png |
| S14 | Chuong 5 (Cutscene Ghe Doi Step 70 & Thanh Tay Boss) | PASS | 37.8s | Cutscene Ghe Doi (Step 70) chay xong sach se -> FlagCh5ChairSeated = true. | screenshots/13_ch5_chair_cutscene.png |
| S15 | Chuong 5 (Luong Hoa Nguon - Trong 10 Ban Tay) | **FAIL** | 12.8s | Luong Hoa Nguon khong dat FlagCh5PetalShared! | screenshots/14_ch5_flowerbed.png |
| S16 | Chuong 5 (Cay Me Anh Trang & Giao Dien Ending) | PASS | 1.1s | Cay Me Anh Trang mo giao dien chon Ending thanh cong (0 loi). | screenshots/15_ch5_ending_ui.png |

## 2. Chi Tiet Runtime Error / Exception
- Khong co bat ky Error/Exception nao trong suot qua trinh choi tu Ch1 den Ch5 Ending!
