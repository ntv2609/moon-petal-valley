# Moonpetal Valley — Báo Cáo Local AI QA Agent v3 (Brain + Hands)

- **Thời điểm:** 2026-12-06 16:43:59
- **Chế độ AI:** `autopilot:gemini-3.5-flash-lite`
- **Tổng số bước đã chơi:** 250
- **Thời gian chạy:** 278.6s
- **Tổng số lỗi phát hiện:** 3

## 1. Danh Sách Lỗi Phát Hiện Được
### #1 [HIGH] [DESIGN] Vật thể không thể tiếp cận bằng A*: unreachable_by_astar
- **Scene:** `MoonpetalValley_MVP` | **Tọa độ Wen:** `(-19.49, 11.58)` | **Bước:** #102
- **Mô tả:** Thuật toán A* không tìm được đường đi tới mục tiêu (có thể bị tường/collider chặn kín).
- **Ảnh chụp:** `screenshots/bug_001_step102_MoonpetalValley_MVP.jpg`

### #2 [MEDIUM] [DESIGN] Wen bị kẹt collider 'UnknownCollider' khi đang chạy A*
- **Scene:** `MoonpetalValley_MVP` | **Tọa độ Wen:** `(-2.72, -0.53)` | **Bước:** #122
- **Mô tả:** Kết quả kỹ năng trước: stuck_on:UnknownCollider
- **Ảnh chụp:** `screenshots/bug_002_step122_MoonpetalValley_MVP.jpg`

### #3 [HIGH] [DESIGN] Vật thể không thể tiếp cận bằng A*: unreachable_by_astar
- **Scene:** `Riverbank_Chapter2` | **Tọa độ Wen:** `(2.25, -7.21)` | **Bước:** #199
- **Mô tả:** Thuật toán A* không tìm được đường đi tới mục tiêu (có thể bị tường/collider chặn kín).
- **Ảnh chụp:** `screenshots/bug_003_step199_Riverbank_Chapter2.jpg`

## 2. Nhật Ký Hành Trình AI Đã Chơi
| Bước | Scene | Tọa độ | Hành động | Kết quả |
|---|---|---|---|---|
| 1 | MoonpetalValley_MVP | (-14.5, 9.5) | `skip_or_advance_dialogue` | skipped_intro |
| 2 | MoonpetalValley_MVP | (-14.5, 9.5) | `skip_or_advance_dialogue` | dialogue_advanced |
| 3 | MoonpetalValley_MVP | (-14.5, 9.5) | `walk_to_and_interact GreenhouseLetterTable` | started_walk_to_and_interact |
| 4 | MoonpetalValley_MVP | (-15.01, 11.04) | `skip_or_advance_dialogue` | dialogue_advanced |
| 5 | MoonpetalValley_MVP | (-15.01, 11.04) | `clear_resource_node GreenhouseDebris` | started_clear_resource_node |
| 6 | MoonpetalValley_MVP | (-12.49, 8.85) | `clear_resource_node GreenhouseDebris` | started_clear_resource_node |
| 7 | MoonpetalValley_MVP | (-18.39, 9.51) | `clear_resource_node GreenhouseDebris` | started_clear_resource_node |
| 8 | MoonpetalValley_MVP | (-18.96, 7.9) | `walk_to_and_interact GreenhouseSeedBox` | started_walk_to_and_interact |
| 9 | MoonpetalValley_MVP | (-17.77, 11.01) | `skip_or_advance_dialogue` | dialogue_advanced |
| 10 | MoonpetalValley_MVP | (-17.77, 11.01) | `walk_to_and_interact GreenhouseTestPlanter` | started_walk_to_and_interact |
| 11 | MoonpetalValley_MVP | (-15.34, 11.12) | `skip_or_advance_dialogue` | dialogue_advanced |
| 12 | MoonpetalValley_MVP | (-15.34, 11.12) | `walk_to_and_interact NPC_Bach` | started_walk_to_and_interact |
| 13 | MoonpetalValley_MVP | (-0.83, -1.97) | `skip_or_advance_dialogue` | dialogue_advanced |
| 14 | MoonpetalValley_MVP | (-0.83, -1.97) | `skip_or_advance_dialogue` | picked_choice_0 |
| 15 | MoonpetalValley_MVP | (-0.83, -1.97) | `skip_or_advance_dialogue` | dialogue_advanced |
| 16 | MoonpetalValley_MVP | (-0.83, -1.97) | `fight_nearby_enemies` | started_fight_nearby_enemies |
| 17 | MoonpetalValley_MVP | (-1.12, -10.0) | `fight_nearby_enemies` | started_fight_nearby_enemies |
| 18 | MoonpetalValley_MVP | (1.87, -7.55) | `fight_nearby_enemies` | started_fight_nearby_enemies |
| 19 | MoonpetalValley_MVP | (14.6, 4.21) | `fight_nearby_enemies` | started_fight_nearby_enemies |
| 20 | MoonpetalValley_MVP | (14.94, 7.89) | `fight_nearby_enemies` | started_fight_nearby_enemies |
| 21 | MoonpetalValley_MVP | (16.57, 8.71) | `walk_to_and_interact GardenMemoryBench` | started_walk_to_and_interact |
| 22 | MoonpetalValley_MVP | (2.12, -5.96) | `skip_or_advance_dialogue` | dialogue_advanced |
| 23 | MoonpetalValley_MVP | (2.12, -5.96) | `go_sleep` | started_go_sleep |
| 24 | MoonpetalValley_MVP | (-15.0, 10.0) | `clear_resource_node DryBranch` | started_clear_resource_node |
| 25 | MoonpetalValley_MVP | (-11.94, 3.02) | `clear_resource_node DryBranch` | started_clear_resource_node |
| 26 | MoonpetalValley_MVP | (-8.1, -2.64) | `clear_resource_node DryBranch` | started_clear_resource_node |
| 27 | MoonpetalValley_MVP | (-3.89, 2.21) | `clear_resource_node DryBranch` | started_clear_resource_node |
| 28 | MoonpetalValley_MVP | (3.92, 2.74) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 29 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 30 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 31 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 32 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 33 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 34 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 35 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 36 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 37 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 38 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 39 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 40 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 41 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 42 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 43 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 44 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 45 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 46 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 47 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 48 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 49 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 50 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 51 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 52 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 53 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 54 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 55 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 56 | MoonpetalValley_MVP | (2.4, 4.28) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 57 | MoonpetalValley_MVP | (2.4, 4.28) | `skip_or_advance_dialogue` | dialogue_advanced |
| 58 | MoonpetalValley_MVP | (2.4, 2.57) | `walk_to_and_interact NPC_Otis` | started_walk_to_and_interact |
| 59 | MoonpetalValley_MVP | (-0.21, 4.51) | `skip_or_advance_dialogue` | dialogue_advanced |
| 60 | MoonpetalValley_MVP | (-0.21, 4.51) | `walk_to_and_interact OtisBrokenMailbox` | started_walk_to_and_interact |
| 61 | MoonpetalValley_MVP | (-0.21, 4.51) | `skip_or_advance_dialogue` | dialogue_advanced |
| 62 | MoonpetalValley_MVP | (-0.21, 4.51) | `walk_to_and_interact MiuCat_Toby` | started_walk_to_and_interact |
| 63 | MoonpetalValley_MVP | (16.11, 6.14) | `skip_or_advance_dialogue` | dialogue_advanced |
| 64 | MoonpetalValley_MVP | (16.11, 6.14) | `walk_to_and_interact MiuCat_Toby` | started_walk_to_and_interact |
| 65 | MoonpetalValley_MVP | (10.02, 3.26) | `walk_to_and_interact NPC_Toby` | started_walk_to_and_interact |
| 66 | MoonpetalValley_MVP | (9.16, 3.0) | `skip_or_advance_dialogue` | dialogue_advanced |
| 67 | MoonpetalValley_MVP | (9.16, 3.0) | `farm_cycle` | started_farm_cycle |
| 68 | MoonpetalValley_MVP | (-14.44, 4.69) | `farm_cycle` | started_farm_cycle |
| 69 | MoonpetalValley_MVP | (-14.45, 6.4) | `farm_cycle` | started_farm_cycle |
| 70 | MoonpetalValley_MVP | (-14.89, 6.72) | `farm_cycle` | started_farm_cycle |
| 71 | MoonpetalValley_MVP | (-14.66, 7.59) | `farm_cycle` | started_farm_cycle |
| 72 | MoonpetalValley_MVP | (-14.87, 7.77) | `go_sleep` | started_go_sleep |
| 73 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 74 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 75 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 76 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 77 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 78 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 79 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 80 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 81 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 82 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 83 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 84 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 85 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 86 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 87 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 88 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 89 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 90 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 91 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 92 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 93 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 94 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 95 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 96 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 97 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 98 | MoonpetalValley_MVP | (-12.83, 11.39) | `farm_cycle` | started_farm_cycle |
| 99 | MoonpetalValley_MVP | (-12.83, 11.3) | `farm_cycle` | started_farm_cycle |
| 100 | MoonpetalValley_MVP | (-12.68, 11.38) | `farm_cycle` | started_farm_cycle |
| 101 | MoonpetalValley_MVP | (-12.68, 10.03) | `farm_cycle` | started_farm_cycle |
| 102 | MoonpetalValley_MVP | (-19.49, 11.58) | `click_active_ui` | returned_to_gameplay |
| 103 | MoonpetalValley_MVP | (-15.0, 11.35) | `farm_cycle` | started_farm_cycle |
| 104 | MoonpetalValley_MVP | (-13.48, 12.21) | `farm_cycle` | started_farm_cycle |
| 105 | MoonpetalValley_MVP | (-13.24, 10.92) | `farm_cycle` | started_farm_cycle |
| 106 | MoonpetalValley_MVP | (-13.59, 12.0) | `farm_cycle` | started_farm_cycle |
| 107 | MoonpetalValley_MVP | (-13.59, 12.0) | `farm_cycle` | started_farm_cycle |
| 108 | MoonpetalValley_MVP | (-13.59, 12.0) | `go_sleep` | started_go_sleep |
| 109 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 110 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 111 | MoonpetalValley_MVP | (-15.0, 10.0) | `farm_cycle` | started_farm_cycle |
| 112 | MoonpetalValley_MVP | (-15.28, 9.15) | `walk_to_and_interact NPC_Hana` | started_walk_to_and_interact |
| 113 | MoonpetalValley_MVP | (-7.68, 3.0) | `skip_or_advance_dialogue` | dialogue_advanced |
| 114 | MoonpetalValley_MVP | (-7.68, 3.0) | `walk_to_and_interact NPC_Bach` | started_walk_to_and_interact |
| 115 | MoonpetalValley_MVP | (-0.67, -1.96) | `skip_or_advance_dialogue` | dialogue_advanced |
| 116 | MoonpetalValley_MVP | (-0.67, -1.96) | `walk_to_and_interact CentralPlantingSpot` | started_walk_to_and_interact |
| 117 | MoonpetalValley_MVP | (-0.18, -7.88) | `click_active_ui` | bundle_bloomed |
| 118 | MoonpetalValley_MVP | (-0.18, -7.88) | `skip_or_advance_dialogue` | dialogue_advanced |
| 119 | MoonpetalValley_MVP | (-0.18, -7.88) | `wait` | ok |
| 120 | MoonpetalValley_MVP | (-0.18, -7.88) | `click_active_ui` | closed_victory_panel |
| 121 | MoonpetalValley_MVP | (-0.18, -7.88) | `walk_to_and_interact Portal_ToRiverbank` | started_walk_to_and_interact |
| 122 | MoonpetalValley_MVP | (-2.72, -0.53) | `walk_to_and_interact NPC_Linh` | started_walk_to_and_interact |
| 123 | MoonpetalValley_MVP | (2.15, 1.09) | `skip_or_advance_dialogue` | dialogue_advanced |
| 124 | MoonpetalValley_MVP | (2.15, 1.09) | `walk_to_and_interact Portal_ToRiverbank` | started_walk_to_and_interact |
| 125 | Riverbank_Chapter2 | (20.5, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 126 | Riverbank_Chapter2 | (13.3, 0.39) | `wait` | ok |
| 127 | Riverbank_Chapter2 | (5.23, 0.5) | `click_active_ui` | crafted_1_items |
| 128 | Riverbank_Chapter2 | (5.1, 0.5) | `click_active_ui` | returned_to_gameplay |
| 129 | Riverbank_Chapter2 | (5.1, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 130 | Riverbank_Chapter2 | (5.17, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 131 | Riverbank_Chapter2 | (5.02, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 132 | Riverbank_Chapter2 | (5.14, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 133 | Riverbank_Chapter2 | (5.13, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 134 | Riverbank_Chapter2 | (5.02, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 135 | Riverbank_Chapter2 | (5.17, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 136 | Riverbank_Chapter2 | (5.1, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 137 | Riverbank_Chapter2 | (5.55, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 138 | Riverbank_Chapter2 | (5.31, 0.38) | `walk_to_pos` | started_walk_to_pos |
| 139 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 140 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 141 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 142 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 143 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 144 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 145 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 146 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 147 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 148 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 149 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 150 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 151 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 152 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 153 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 154 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 155 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 156 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 157 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 158 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 159 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 160 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 161 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 162 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 163 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 164 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 165 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 166 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 167 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_pos` | started_walk_to_pos |
| 168 | Riverbank_Chapter2 | (4.87, 0.26) | `walk_to_and_interact NPC_Kael` | started_walk_to_and_interact |
| 169 | Riverbank_Chapter2 | (9.48, 3.51) | `skip_or_advance_dialogue` | dialogue_advanced |
| 170 | Riverbank_Chapter2 | (9.48, 3.51) | `walk_to_and_interact RiversideWaitBench` | started_walk_to_and_interact |
| 171 | Riverbank_Chapter2 | (9.57, -0.81) | `walk_to_and_interact Clue_WoodShavings` | started_walk_to_and_interact |
| 172 | Riverbank_Chapter2 | (10.19, 1.36) | `skip_or_advance_dialogue` | dialogue_advanced |
| 173 | Riverbank_Chapter2 | (10.19, 1.36) | `walk_to_and_interact FerryBoat_East` | started_walk_to_and_interact |
| 174 | Riverbank_Chapter2 | (7.35, -7.2) | `wait` | ok |
| 175 | Riverbank_Chapter2 | (-1.66, -7.32) | `click_active_ui` | returned_to_gameplay |
| 176 | Riverbank_Chapter2 | (-10.5, -7.5) | `walk_to_and_interact NPC_Mara` | started_walk_to_and_interact |
| 177 | Riverbank_Chapter2 | (-9.94, -0.59) | `skip_or_advance_dialogue` | dialogue_advanced |
| 178 | Riverbank_Chapter2 | (-9.94, -0.59) | `walk_to_and_interact Clue_MudFootprints` | started_walk_to_and_interact |
| 179 | Riverbank_Chapter2 | (-10.53, -1.39) | `skip_or_advance_dialogue` | dialogue_advanced |
| 180 | Riverbank_Chapter2 | (-10.53, -1.39) | `walk_to_and_interact FerryBoat_West` | started_walk_to_and_interact |
| 181 | Riverbank_Chapter2 | (-4.36, -7.19) | `wait` | ok |
| 182 | Riverbank_Chapter2 | (3.44, -7.31) | `click_active_ui` | returned_to_gameplay |
| 183 | Riverbank_Chapter2 | (10.5, -7.5) | `walk_to_and_interact Clue_OtisNote` | started_walk_to_and_interact |
| 184 | Riverbank_Chapter2 | (21.52, 3.84) | `click_active_ui` | returned_to_gameplay |
| 185 | Riverbank_Chapter2 | (21.52, 3.84) | `walk_to_and_interact NPC_Otis_Ch2` | started_walk_to_and_interact |
| 186 | Riverbank_Chapter2 | (21.52, 3.84) | `skip_or_advance_dialogue` | dialogue_advanced |
| 187 | Riverbank_Chapter2 | (21.52, 3.84) | `walk_to_and_interact BountyBoard_EastBank` | started_walk_to_and_interact |
| 188 | Riverbank_Chapter2 | (14.38, 2.95) | `click_active_ui` | no_active_quest_ui |
| 189 | Riverbank_Chapter2 | (14.38, 2.95) | `walk_to_and_interact KaelForge_EastWorkshop` | started_walk_to_and_interact |
| 190 | Riverbank_Chapter2 | (13.39, 4.97) | `click_active_ui` | no_active_quest_ui |
| 191 | Riverbank_Chapter2 | (13.39, 4.97) | `walk_to_and_interact NPC_Kael` | started_walk_to_and_interact |
| 192 | Riverbank_Chapter2 | (10.78, 2.9) | `skip_or_advance_dialogue` | dialogue_advanced |
| 193 | Riverbank_Chapter2 | (10.78, 2.9) | `walk_to_and_interact RiversideWaitBench` | started_walk_to_and_interact |
| 194 | Riverbank_Chapter2 | (9.94, -0.79) | `walk_to_and_interact BrewingCauldron_EastNursery` | started_walk_to_and_interact |
| 195 | Riverbank_Chapter2 | (14.12, -2.68) | `click_active_ui` | no_active_quest_ui |
| 196 | Riverbank_Chapter2 | (14.12, -2.68) | `walk_to_and_interact FerryBoat_East` | started_walk_to_and_interact |
| 197 | Riverbank_Chapter2 | (7.68, -7.23) | `click_active_ui` | returned_to_gameplay |
| 198 | Riverbank_Chapter2 | (4.95, -7.28) | `walk_to_and_interact NPC_Mara` | started_walk_to_and_interact |
| 199 | Riverbank_Chapter2 | (2.25, -7.21) | `wait` | ok |
| 200 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 201 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 202 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 203 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 204 | Riverbank_Chapter2 | (-10.5, -7.5) | `click_active_ui` | returned_to_gameplay |
| 205 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 206 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 207 | Riverbank_Chapter2 | (-10.5, -7.5) | `wait` | ok |
| 208 | Riverbank_Chapter2 | (-10.5, -7.5) | `load_chapter` | loading_ch2 |
| 209 | Riverbank_Chapter2 | (20.5, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 210 | Riverbank_Chapter2 | (11.73, 0.41) | `wait` | ok |
| 211 | Riverbank_Chapter2 | (5.1, 0.5) | `click_active_ui` | returned_to_gameplay |
| 212 | Riverbank_Chapter2 | (5.1, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 213 | Riverbank_Chapter2 | (5.1, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 214 | Riverbank_Chapter2 | (5.13, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 215 | Riverbank_Chapter2 | (5.11, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 216 | Riverbank_Chapter2 | (5.04, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 217 | Riverbank_Chapter2 | (5.55, 0.5) | `walk_to_pos` | started_walk_to_pos |
| 218 | Riverbank_Chapter2 | (5.22, 0.35) | `walk_to_pos` | started_walk_to_pos |
| 219 | Riverbank_Chapter2 | (4.85, 0.41) | `walk_to_pos` | started_walk_to_pos |
| 220 | Riverbank_Chapter2 | (4.85, 0.41) | `walk_to_pos` | started_walk_to_pos |
| 221 | Riverbank_Chapter2 | (4.85, 0.41) | `walk_to_and_interact NPC_Kael` | started_walk_to_and_interact |
| 222 | Riverbank_Chapter2 | (8.08, 0.59) | `skip_or_advance_dialogue` | dialogue_advanced |
| 223 | Riverbank_Chapter2 | (8.08, 0.59) | `walk_to_and_interact Clue_WoodShavings` | started_walk_to_and_interact |
| 224 | Riverbank_Chapter2 | (10.03, 1.11) | `skip_or_advance_dialogue` | dialogue_advanced |
| 225 | Riverbank_Chapter2 | (10.03, 1.11) | `walk_to_and_interact FerryBoat_East` | started_walk_to_and_interact |
| 226 | Riverbank_Chapter2 | (5.93, -7.19) | `wait` | ok |
| 227 | Riverbank_Chapter2 | (-2.1, -7.29) | `click_active_ui` | returned_to_gameplay |
| 228 | Riverbank_Chapter2 | (-10.5, -7.5) | `walk_to_and_interact NPC_Mara` | started_walk_to_and_interact |
| 229 | Riverbank_Chapter2 | (-9.94, -0.59) | `skip_or_advance_dialogue` | dialogue_advanced |
| 230 | Riverbank_Chapter2 | (-9.94, -0.59) | `walk_to_and_interact Clue_MudFootprints` | started_walk_to_and_interact |
| 231 | Riverbank_Chapter2 | (-10.53, -1.39) | `skip_or_advance_dialogue` | dialogue_advanced |
| 232 | Riverbank_Chapter2 | (-10.53, -1.39) | `walk_to_and_interact FerryBoat_West` | started_walk_to_and_interact |
| 233 | Riverbank_Chapter2 | (-4.6, -7.18) | `wait` | ok |
| 234 | Riverbank_Chapter2 | (3.44, -7.31) | `click_active_ui` | returned_to_gameplay |
| 235 | Riverbank_Chapter2 | (10.5, -7.5) | `walk_to_and_interact Clue_OtisNote` | started_walk_to_and_interact |
| 236 | Riverbank_Chapter2 | (21.54, 3.82) | `click_active_ui` | returned_to_gameplay |
| 237 | Riverbank_Chapter2 | (21.54, 3.82) | `walk_to_and_interact NPC_Otis_Ch2` | started_walk_to_and_interact |
| 238 | Riverbank_Chapter2 | (21.54, 3.82) | `skip_or_advance_dialogue` | dialogue_advanced |
| 239 | Riverbank_Chapter2 | (21.54, 3.82) | `walk_to_and_interact BountyBoard_EastBank` | started_walk_to_and_interact |
| 240 | Riverbank_Chapter2 | (14.39, 2.94) | `click_active_ui` | no_active_quest_ui |
| 241 | Riverbank_Chapter2 | (14.39, 2.94) | `walk_to_and_interact KaelForge_EastWorkshop` | started_walk_to_and_interact |
| 242 | Riverbank_Chapter2 | (13.4, 4.96) | `click_active_ui` | no_active_quest_ui |
| 243 | Riverbank_Chapter2 | (13.4, 4.96) | `walk_to_and_interact NPC_Kael` | started_walk_to_and_interact |
| 244 | Riverbank_Chapter2 | (10.79, 2.9) | `skip_or_advance_dialogue` | dialogue_advanced |
| 245 | Riverbank_Chapter2 | (10.79, 2.9) | `walk_to_and_interact RiversideWaitBench` | started_walk_to_and_interact |
| 246 | Riverbank_Chapter2 | (9.95, -0.79) | `walk_to_and_interact BrewingCauldron_EastNursery` | started_walk_to_and_interact |
| 247 | Riverbank_Chapter2 | (14.13, -2.68) | `click_active_ui` | no_active_quest_ui |
| 248 | Riverbank_Chapter2 | (14.13, -2.68) | `walk_to_and_interact FerryBoat_East` | started_walk_to_and_interact |
| 249 | Riverbank_Chapter2 | (7.73, -7.23) | `click_active_ui` | returned_to_gameplay |
| 250 | Riverbank_Chapter2 | (4.96, -7.28) | `walk_to_and_interact NPC_Mara` | started_walk_to_and_interact |
