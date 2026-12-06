#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
moonpetal_ai_qa_agent.py (v3 — Brain + Hands: A* Pathfinding + Macro Skills + Rate-Limit Safe)
100% Python 3 stdlib (khong can pip install).

Che do chay:
  1. Gemini Vision + Hands (thong minh nhat, tu giu <12 RPM khong dinh 429):
       python moonpetal_ai_qa_agent.py --backend gemini --model gemini-3.5-flash-lite --steps 80
  2. Autopilot Thong Minh 100% Khong Can API Key (tu doc objective, don Nha Kinh, noi chuyen NPC, danh quai):
       python moonpetal_ai_qa_agent.py --backend autopilot --steps 120
"""

import argparse
import base64
import datetime
import json
import os
import sys
import time
import urllib.error
import urllib.request

BRIDGE_URL = "http://127.0.0.1:17777"
REPORT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_ai_qa_reports")
SHOT_DIR = os.path.join(REPORT_DIR, "screenshots")

SYSTEM_PROMPT = """Bạn là Senior Game QA Tester đang điều khiển nhân vật Wen chơi game 2D RPG "Moonpetal Valley" thông qua hệ thống TAY CHÂN THÔNG MINH (đã có sẵn tìm đường A* tự né tường, tự đổi công cụ, tự đánh combo).

CÁC KỸ NĂNG CẤP CAO (MACRO SKILLS) BẠN CÓ THỂ GỌI:
1. `skip_or_advance_dialogue` (choiceIndex: 0 hoặc 1): Khi `isIntroPlaying` hoặc `isDialogueActive` là true, hoặc khi đang hiện lựa chọn.
2. `clear_resource_node` (nodeType: "GreenhouseDebris" hoặc "DryBranch" hoặc ""): Wen tự cầm đúng Cuốc/Rìu, tự đi A* tới bụi cỏ/đá/cành khô gần nhất và dọn sạch! Dùng ngay khi `objective` bảo dọn Nhà Kính hoặc gom gỗ!
3. `walk_to_and_interact` (targetName: "<đúng tên GameObject trong nearbyInteractables>"): Wen tự tìm đường A* đi vòng qua mọi tường/cửa tới đúng NPC/bàn/hộp gỗ/lò rèn/lửa trại/ghế đá/cây mẹ và bấm [E]!
4. `fight_nearby_enemies` (duration: 7.5): Wen tự cầm Liềm mạnh nhất, tự áp sát đánh combo 3 đòn, né đòn, tự uống thuốc khi máu thấp để dọn sạch quái gần đó!
5. `farm_cycle` (mode: "till_plant_water" hoặc "harvest"): Wen tự cuốc đất, gieo hạt, tưới nước hoặc thu hoạch cây chín!
6. `sheathe_chair`: Cất Liềm ở Pha 3 Chương 5 trước khi ngồi Ghế Đôi.
7. `save_load_check`: Kiểm tra thử Save -> Load tại scene hiện tại xem có lỗi không.
8. `load_chapter` (chapter: "ch1"|"ch2"|"ch2_swamp"|"ch4"|"ch4_flashback"|"ch5"): Chuyển chương kế tiếp sau khi đã kiểm thử xong scene hiện tại.
9. `recover_gameplay`: Chỉ dùng khi game bị kẹt softlock lâu trong Cutscene/UI.

QUY TẮC CHƠI THÔNG MINH:
- LUÔN bám sát `objective` (nhiệm vụ hiện tại)!
  * Nếu `objective` bảo "Đọc bức thư" -> gọi `walk_to_and_interact` tới bàn thư (`LetterTable` / vật thể có prompt đọc thư).
  * Nếu `objective` bảo "Dọn 3 cụm cỏ/đá vụn" và `nearbyResourceNodes` có `GreenhouseDebris` -> gọi `clear_resource_node` với `nodeType: "GreenhouseDebris"`!
  * Nếu `objective` bảo "Mở Hộp Gỗ" / "Bồn Ươm" / "gặp Ông Bach" -> gọi `walk_to_and_interact` với đúng `targetName` trong `nearbyInteractables`.
  * Nếu `objective` bảo diệt Slime / quái hoặc có `nearbyEnemies` gần < 8m -> gọi `fight_nearby_enemies` (`duration: 7.5`).
- Quan sát KỸ ảnh chụp màn hình để phát hiện lỗi thật: đè chữ UI, vỡ font tiếng Việt, sai lớp Y-Sort, thoại sai chính tả, vật thể không thể tiếp cận (`lastSkillUnreachable: true`).

Chỉ trả về DUY NHẤT 1 JSON hợp lệ (không bọc ```):
{
  "observation": "Tóm tắt ngắn những gì thấy trên ảnh & objective",
  "bugs": [
    {"severity": "CRITICAL|HIGH|MEDIUM|LOW", "category": "CODE|LOGIC|DESIGN|UI|DIALOGUE|VISUAL", "title": "Tên lỗi", "description": "Chi tiết lỗi"}
  ],
  "thought": "Kế hoạch bước tiếp theo theo objective",
  "action": {
    "action": "walk_to_and_interact|clear_resource_node|fight_nearby_enemies|farm_cycle|skip_or_advance_dialogue|sheathe_chair|save_load_check|load_chapter|recover_gameplay|wait",
    "targetName": "",
    "nodeType": "",
    "mode": "",
    "chapter": "",
    "duration": 7.0,
    "choiceIndex": 0
  }
}"""


def http_get_json(path, timeout=8):
    req = urllib.request.Request(BRIDGE_URL + path, method="GET")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8", errors="replace"))


def http_get_bytes(path, timeout=8):
    req = urllib.request.Request(BRIDGE_URL + path, method="GET")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return resp.read()


def http_post_json(path, payload, timeout=8):
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(
        BRIDGE_URL + path,
        data=data,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8", errors="replace"))


def call_gemini_vision(api_key, model, state, jpg_bytes, history_summary, interacted_list):
    url = f"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={api_key}"
    b64_img = base64.b64encode(jpg_bytes).decode("ascii")
    user_text = (
        f"TRẠNG THÁI GAME:\n{json.dumps(state, ensure_ascii=False)}\n\n"
        f"ĐÃ TƯƠNG TÁC: {json.dumps(interacted_list, ensure_ascii=False)}\n"
        f"LỊCH SỬ GẦN ĐÂY:\n{history_summary}\n\n"
        "Trả về duy nhất 1 JSON hành động thông minh nhất."
    )
    body = {
        "system_instruction": {"parts": [{"text": SYSTEM_PROMPT}]},
        "contents": [
            {
                "role": "user",
                "parts": [
                    {"text": user_text},
                    {"inline_data": {"mime_type": "image/jpeg", "data": b64_img}},
                ],
            }
        ],
        "generationConfig": {"temperature": 0.15, "responseMimeType": "application/json"},
    }
    req = urllib.request.Request(
        url,
        data=json.dumps(body).encode("utf-8"),
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    try:
        with urllib.request.urlopen(req, timeout=45) as resp:
            res = json.loads(resp.read().decode("utf-8", errors="replace"))
    except urllib.error.HTTPError as ex:
        err_body = ex.read().decode("utf-8", errors="replace")[:350]
        raise RuntimeError(f"HTTP {ex.code}: {err_body}")
    return parse_ai_json(res["candidates"][0]["content"]["parts"][0]["text"].strip())


def parse_ai_json(raw_text):
    text = raw_text.strip()
    if text.startswith("```"):
        lines = text.splitlines()
        if lines and lines[0].startswith("```"):
            lines = lines[1:]
        if lines and lines[-1].strip() == "```":
            lines = lines[:-1]
        text = "\n".join(lines).strip()
    return json.loads(text)


def parse_inv_count(inv_list, item_id):
    prefix = item_id + "x"
    for entry in inv_list or []:
        if isinstance(entry, str) and entry.startswith(prefix):
            try:
                return int(entry[len(prefix):])
            except ValueError:
                return 0
    return 0


def parse_clock_hour(clock_str):
    if not clock_str or ":" not in clock_str:
        return 12
    try:
        return int(clock_str.split(":", 1)[0].strip())
    except ValueError:
        return 12


def find_matching_interactable(inters, keywords, scene, interacted_set, recent_cooldown, step,
                               allow_reinteract=True, exclude_kinds=None, only_kinds=None):
    """Tim vat the/NPC khop tu khoa nhiem vu, loc theo semantic kind de KHONG BAO GIO bam nham portal/do ngang."""
    exclude_kinds = set(exclude_kinds or ())
    only_kinds = set(only_kinds or ())
    for kw in keywords:
        kw_l = kw.lower()
        for it in inters:
            kind = it.get("kind", "prop")
            if kind in exclude_kinds:
                continue
            if only_kinds and kind not in only_kinds:
                continue
            name = it.get("name", "")
            prompt = it.get("prompt", "")
            hay = (name + " " + prompt).lower()
            if kw_l not in hay:
                continue
            key = f"{scene}::{name}"
            if not allow_reinteract and key in interacted_set:
                continue
            last_step = recent_cooldown.get(key, -99)
            if step - last_step <= 1:
                continue
            return it
    return None


def find_portal_to(inters, target_scene_sub, scene, recent_cooldown, step):
    """Tim dung cong dich chuyen dan toi target_scene_sub (KHONG bao gio bam cong quay nguoc)."""
    sub = target_scene_sub.lower()
    for it in inters:
        if it.get("kind") != "portal":
            continue
        ts = (it.get("targetScene") or "").lower()
        hay = (it.get("name", "") + " " + it.get("prompt", "") + " " + ts).lower()
        if sub in ts or sub in hay:
            key = f"{scene}::{it['name']}"
            if step - recent_cooldown.get(key, -99) <= 2:
                continue
            return it
    return None


def river_bank_side(x):
    """Trong Riverbank_Chapter2: Bo Dong co x >= 0, Bo Tay co x < 0."""
    return "east" if float(x) >= 0.0 else "west"


def route_to_riverbank_target(target_it, player_x, inters, scene, recent_cooldown, step, reason_text):
    """Neu dang o Riverbank_Chapter2 va muc tieu nam o bo ben kia song -> chi di Do Ngang sang dung bo do, tuyet doi khong di nguoc lai!"""
    if scene == "Riverbank_Chapter2" and target_it is not None:
        my_bank = river_bank_side(player_x)
        tgt_bank = river_bank_side(target_it.get("x", player_x))
        if my_bank != tgt_bank:
            # Tim chiec Do Ngang nam o bo HIEN TAI (my_bank) va cho sang bo MUC TIEU (tgt_bank)
            for it in inters:
                if it.get("kind") != "ferry":
                    continue
                ferry_bank = river_bank_side(it.get("x", player_x))
                dest_bank = river_bank_side(it.get("destX", player_x))
                if ferry_bank == my_bank and dest_bank == tgt_bank:
                    key = f"{scene}::{it['name']}"
                    if step - recent_cooldown.get(key, -99) <= 2:
                        continue
                    return {
                        "observation": f"Mục tiêu '{target_it['name']}' ở bờ {tgt_bank}, Wen đang ở bờ {my_bank}",
                        "bugs": [],
                        "thought": f"Đi Đò Ngang sang bờ {tgt_bank} để tới {target_it['name']}",
                        "action": {"action": "walk_to_and_interact", "targetName": it["name"]},
                    }
    return {
        "observation": f"Tìm thấy mục tiêu nhiệm vụ: {target_it['name']} ({target_it.get('prompt','')})",
        "bugs": [],
        "thought": reason_text,
        "action": {"action": "walk_to_and_interact", "targetName": target_it["name"]},
    }


def autopilot_decide(state, interacted_set, recent_cooldown, step, objective_stall_steps, chapter_order, chapter_idx):
    """Bo nao 5-Chuong Anti-PingPong: Biet dung Scene, dung Bo Song, dung Guong/UI/Stamina/Giac Ngu."""
    if state.get("isIntroPlaying") or state.get("isDialogueActive") or state.get("dialogueChoicesShowing"):
        return {
            "observation": "Đang mở Intro/Hội thoại",
            "bugs": [],
            "thought": "Đọc và chuyển tiếp hội thoại",
            "action": {"action": "skip_or_advance_dialogue", "choiceIndex": 0},
        }

    gstate = state.get("gameState") or "Unknown"
    if gstate in ("BundleUI", "ForgeUI", "WorkbenchUI"):
        return {
            "observation": f"Đang mở giao diện nhiệm vụ ({gstate})",
            "bugs": [],
            "thought": "Tự động đóng góp / chế tạo / rèn vũ khí trong UI",
            "action": {"action": "click_active_ui"},
        }
    if gstate not in ("Gameplay", "Unknown"):
        if objective_stall_steps >= 2:
            return {
                "observation": f"Đang ở màn hình {gstate} -> đóng/xác nhận UI",
                "bugs": [],
                "thought": "Xác nhận hoặc đóng bảng thông báo",
                "action": {"action": "click_active_ui"},
            }
        return {
            "observation": f"Trạng thái {gstate}",
            "bugs": [],
            "thought": "Chờ cutscene/chuyển cảnh",
            "action": {"action": "wait", "duration": 1.2},
        }

    obj_raw = state.get("objective") or ""
    obj = obj_raw.lower()
    scene = state.get("scene") or ""
    ppos = state.get("playerPos") or {"x": 0.0, "y": 0.0}
    px = float(ppos.get("x", 0.0))
    resources = state.get("nearbyResourceNodes") or []
    enemies = state.get("nearbyEnemies") or []
    inters = state.get("nearbyInteractables") or []
    inv = state.get("inventory") or []
    farm = state.get("farmSummary") or {}

    stamina = int(state.get("stamina", 100))
    max_sta = max(1, int(state.get("maxStamina", 100)))
    hour = parse_clock_hour(state.get("clock", "08:00"))
    prev_res = state.get("lastSkillResult") or ""
    relay_active = bool(state.get("relayActive", False))
    market_active = bool(state.get("marketActive", False))

    # 1. UU TIEN SINH TON: Kiet suc (Stamina <= 18 hoac <= 20%) hoac qua khuya (>= 23h) -> Ngu hoi full Stamina!
    # (Ngoai tru luc dang cho su kien 18:30+ ban dem hoac dang chay Relay/Cho Dem)
    need_night = any(k in obj for k in ["18:30", "ban đêm", "chuyền đèn", "khai mạc chợ đêm"])
    if not relay_active and not market_active:
        if stamina <= 18 or (stamina / max_sta) <= 0.20 or prev_res == "low_stamina_stop" or ((hour >= 23 or hour < 6) and not need_night):
            return {
                "observation": f"Thể lực thấp ({stamina}/{max_sta}) hoặc đã khuya ({state.get('clock','')})",
                "bugs": [],
                "thought": f"Về giường/lửa trại ngủ hồi đầy 100% Stamina ({stamina}/{max_sta})",
                "action": {"action": "go_sleep"},
            }

    # 2. Tu ve khi quai ap sat ngay truoc mat (<= 2.6m)
    if enemies and enemies[0].get("dist", 99) <= 2.6:
        return {
            "observation": f"Quái áp sát ({enemies[0]['name']} cách {enemies[0]['dist']}m)",
            "bugs": [],
            "thought": "Tự vệ đánh quái áp sát",
            "action": {"action": "fight_nearby_enemies", "duration": 5.0},
        }

    # =========================================================================
    # 3. XU LY CHUYEN SCENE CO DIEU KIEN (TUYET DOI KHONG TELE QUA LAI!)
    # =========================================================================
    # Can sang Bo Song (Riverbank_Chapter2) nhung dang o Lang Chinh
    if scene == "MoonpetalValley_MVP" and any(k in obj for k in ["sang bờ sông", "tới đầu cây cầu", "biển chỉ dẫn rìa tây-nam", "chương 2", "rừng phía bắc", "khai hội chợ đêm", "7 gian hàng"]):
        portal = find_portal_to(inters, "Riverbank_Chapter2", scene, recent_cooldown, step)
        if portal:
            return {"observation": "Cần sang Bờ Sông làm nhiệm vụ", "bugs": [], "thought": f"Đi cổng sang Bờ Sông ({portal['name']})", "action": {"action": "walk_to_and_interact", "targetName": portal["name"]}}

    # Can ve Lang Chinh (MoonpetalValley_MVP) nhung dang o Bo Song
    if scene == "Riverbank_Chapter2" and any(k in obj for k in ["quay về làng chính", "gặp linh ở quảng trường", "tiệm bánh bà hana", "bàn chuẩn bị chợ đêm"]):
        if not ("hái hoa cúc sông" in obj and parse_inv_count(inv, "item_river_daisy") < 4):
            portal = find_portal_to(inters, "MoonpetalValley_MVP", scene, recent_cooldown, step)
            if portal:
                return {"observation": "Cần quay về Làng Chính làm nhiệm vụ", "bugs": [], "thought": f"Đi cổng về Làng Chính ({portal['name']})", "action": {"action": "walk_to_and_interact", "targetName": portal["name"]}}

    # Can sang Rung Thi Tham (NorthForest_Chapter4) nhung dang o Bo Song
    if scene == "Riverbank_Chapter2" and any(k in obj for k in ["rừng thì thầm", "rừng phía bắc", "tiến vào rừng"]):
        portal = find_portal_to(inters, "NorthForest_Chapter4", scene, recent_cooldown, step)
        if portal:
            return {"observation": "Cần tiến vào Rừng Thì Thầm (Chương 4)", "bugs": [], "thought": f"Tới Biển Chỉ Đường vào Rừng Bắc ({portal['name']})", "action": {"action": "walk_to_and_interact", "targetName": portal["name"]}}

    # Can len Dinh Suong Mu (MistPeak_Chapter5) nhung dang o Rung Bac
    if scene == "NorthForest_Chapter4" and any(k in obj for k in ["đỉnh sương mù", "cổng bắc rừng thì thầm"]):
        portal = find_portal_to(inters, "MistPeak_Chapter5", scene, recent_cooldown, step)
        if portal:
            return {"observation": "Cần lên Đỉnh Sương Mù (Chương 5)", "bugs": [], "thought": f"Qua Cổng Bắc lên Đỉnh Sương Mù ({portal['name']})", "action": {"action": "walk_to_and_interact", "targetName": portal["name"]}}

    # =========================================================================
    # 4. NHIEM VU CHUONG 1 (MO DAU + 3 TUI HAT + BON HOA TRUNG TAM)
    # =========================================================================
    if "bức thư" in obj or "bàn gỗ" in obj:
        it = find_matching_interactable(inters, ["thư", "letter", "bàn"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": f"Mục tiêu: {it['name']}", "bugs": [], "thought": "Đọc bức thư trên Bàn Gỗ", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if ("cỏ/đá vụn" in obj or "dọn nhà kính" in obj) and any(r.get("type") == "GreenhouseDebris" for r in resources):
        return {"observation": "Còn cỏ/đá vụn Nhà Kính", "bugs": [], "thought": "Dùng A* + Cuốc/Rìu dọn cỏ đá Nhà Kính", "action": {"action": "clear_resource_node", "nodeType": "GreenhouseDebris"}}

    if "hộp gỗ" in obj or "đánh thức lumi" in obj:
        it = find_matching_interactable(inters, ["hộp", "seedbox", "box"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": f"Mục tiêu: {it['name']}", "bugs": [], "thought": "Mở Hộp Gỗ Của Bà đánh thức Lumi", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if "bồn ươm" in obj:
        it = find_matching_interactable(inters, ["bồn ươm", "planter", "test"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": f"Mục tiêu: {it['name']}", "bugs": [], "thought": "Gieo thử hạt tại Bồn Ươm Nhỏ", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if "gặp ông bach" in obj or "4 trang sổ tay" in obj:
        it = find_matching_interactable(inters, ["bach"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": f"Gặp {it['name']}", "bugs": [], "thought": "Đi A* tới gặp Ông Bach làm nhiệm vụ", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if "bọt sương đen" in obj or "thanh tẩy vườn xưa" in obj:
        if enemies:
            return {"observation": f"Còn {len(enemies)} Bọt Sương Đen", "bugs": [], "thought": "Săn diệt Bọt Sương Đen trong Vườn Ông Bach", "action": {"action": "fight_nearby_enemies", "duration": 8.0}}

    if "ghế đôi" in obj or "lau sạch" in obj:
        it = find_matching_interactable(inters, ["ghế", "bench", "chair"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": f"Tìm thấy {it['name']}", "bugs": [], "thought": "Lau sạch Chiếc Ghế Đôi Kỷ Niệm", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if "gom 3 túi hạt" in obj or "bác otis" in obj or "cậu bé toby" in obj or "bà hana" in obj:
        wood = parse_inv_count(inv, "item_branch_wood")
        barley = parse_inv_count(inv, "item_dew_barley")
        seeds = parse_inv_count(inv, "item_dew_barley_seed")

        if "otis" in obj or "hòm thư" in obj:
            if wood >= 10:
                it = find_matching_interactable(inters, ["otis", "hòm thư", "mailbox"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
                if it:
                    return {"observation": f"Đã đủ {wood}/10 Gỗ cho Bác Otis", "bugs": [], "thought": f"Giao 10 Gỗ sửa Hòm Thư ({it['name']})", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}
            elif any(r.get("type") == "DryBranch" for r in resources):
                return {"observation": f"Cần gỗ sửa Hòm Thư ({wood}/10)", "bugs": [], "thought": f"Chặt cành khô lấy gỗ cho Bác Otis ({wood}/10)", "action": {"action": "clear_resource_node", "nodeType": "DryBranch"}}

        if "toby" in obj or "mèo miu" in obj:
            miu = find_matching_interactable(inters, ["miu"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
            if miu:
                mp = (miu.get("prompt") or "").lower()
                if "sợ" in mp and enemies:
                    return {"observation": "Mèo Miu đang sợ quái gần đó", "bugs": [], "thought": "Diệt quái Rìa Rừng Phía Đông cứu Mèo Miu", "action": {"action": "fight_nearby_enemies", "duration": 8.0}}
                if "an ủi" in mp:
                    return {"observation": "Mèo Miu đã hết sợ", "bugs": [], "thought": "An ủi Mèo Miu đưa về cho Toby", "action": {"action": "walk_to_and_interact", "targetName": miu["name"]}}
            toby = find_matching_interactable(inters, ["toby"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
            if toby:
                return {"observation": "Quay lại gặp Cậu Bé Toby", "bugs": [], "thought": "Trả nhiệm vụ cứu Mèo Miu cho Toby", "action": {"action": "walk_to_and_interact", "targetName": toby["name"]}}

        if "hana" in obj or "lúa mạch" in obj:
            if barley >= 4:
                hana = find_matching_interactable(inters, ["hana"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
                if hana:
                    return {"observation": f"Đã đủ {barley}/4 Lúa Mạch!", "bugs": [], "thought": "Giao 4 Lúa Mạch Sương Mai cho Bà Hana", "action": {"action": "walk_to_and_interact", "targetName": hana["name"]}}
            else:
                ready = int(farm.get("readyHarvest", 0))
                need_care = int(farm.get("untilled", 0)) + int(farm.get("tilledDry", 0)) + int(farm.get("plantedUnwatered", 0))
                planted_ok = int(farm.get("plantedWatered", 0))
                if ready > 0:
                    return {"observation": f"Có {ready} ô Lúa Mạch chín", "bugs": [], "thought": "Thu hoạch Lúa Mạch Sương Mai", "action": {"action": "farm_cycle", "mode": "harvest"}}
                if planted_ok >= 4 or (planted_ok > 0 and seeds == 0 and int(farm.get("plantedUnwatered", 0)) == 0):
                    return {"observation": f"Đã gieo tưới {planted_ok} ô Lúa Mạch, chờ lớn", "bugs": [], "thought": "Về giường ngủ qua ngày mới cho Lúa Mạch lớn", "action": {"action": "go_sleep"}}
                if need_care > 0:
                    return {"observation": f"Chăm vườn ({barley}/4 Lúa Mạch, {seeds} hạt)", "bugs": [], "thought": "Cuốc đất, gieo hạt & tưới Lúa Mạch", "action": {"action": "farm_cycle", "mode": "all"}}

    if "bồn hoa trung tâm" in obj or "khay đóng góp" in obj:
        it = find_matching_interactable(inters, ["bồn hoa", "planting", "trung tâm", "gói ký ức"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return {"observation": "Đủ điều kiện nở hoa Vườn Xưa!", "bugs": [], "thought": "Mở Khay Đóng Góp & Cùng Gieo Hạt", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    # =========================================================================
    # 5. NHIEM VU CHUONG 2 (BO SONG & DAM LAY — BIET CHINH XAC BO DONG / BO TAY!)
    # =========================================================================
    # 5a. Dang trong Dem Chuyen Den (Lantern Relay)
    if relay_active:
        st_it = find_matching_interactable(inters, ["đèn", "búa", "trạm", "station", "relay", "chuyền"], scene, interacted_set, recent_cooldown, step, only_kinds=["relay"])
        if st_it:
            return route_to_riverbank_target(st_it, px, inters, scene, recent_cooldown, step, f"Tương tác trạm Đêm Chuyền Đèn ({st_it['name']})")

    # 5b. Buoc 1/8: Tien ve phia Tay toi dau cay cau gay kiem tra
    if "cầu gãy" in obj or "nhịp cầu" in obj:
        it = find_matching_interactable(inters, ["cầu", "bridge"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if it:
            return route_to_riverbank_target(it, px, inters, scene, recent_cooldown, step, "Kiểm tra đầu cây cầu gãy")
        bpos = state.get("bridgePos")
        if bpos:
            return {"observation": "Đi tới vị trí cầu gãy", "bugs": [], "thought": "Tiến tới đầu cây cầu gãy kiểm tra", "action": {"action": "walk_to_pos", "x": float(bpos["x"]) + 2.5, "y": float(bpos["y"])}}

    # 5c. Buoc can cho den 18:30 (Ngoi Ghe Da Bo Song)
    if ("18:30" in obj or "ban đêm" in obj) and hour < 18:
        dusk_it = find_matching_interactable(inters, ["chờ", "hoàng hôn", "ghế đá", "dusk", "18:30"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if dusk_it:
            return route_to_riverbank_target(dusk_it, px, inters, scene, recent_cooldown, step, "Ngồi Ghế Đá Bờ Sông chờ đến 18:30")

    # 5d. Cac muc tieu cu the tren Bo Dong / Bo Tay (tu dong dung Do Ngang CHI KHI khac bo!)
    ch2_targets = [
        (["ông kael", "kael"], ["kael"], None),
        (["bà mara", "mara"], ["mara"], None),
        (["phoi bào"], ["phoi", "bào", "clue"], ["clue", "prop"]),
        (["dấu ủng"], ["dấu ủng", "bùn", "clue"], ["clue", "prop"]),
        (["sổ ghi chép"], ["sổ", "otis", "clue"], ["clue", "prop"]),
        (["dư âm đèn bão", "dư âm đêm bão", "ánh soi"], ["dư âm", "echo"], ["echo", "prop"]),
        (["đêm chuyền đèn"], ["chuyền đèn", "đầu cầu", "relay", "station"], ["relay", "prop"]),
    ]
    for triggers, kws, okinds in ch2_targets:
        if any(t in obj for t in triggers):
            it = find_matching_interactable(inters, kws, scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"], only_kinds=okinds)
            if it:
                return route_to_riverbank_target(it, px, inters, scene, recent_cooldown, step, f"Làm nhiệm vụ Chương 2: {it['name']}")

    # 5e. Buoc 6/8: Dam Lay Bo Tay -> vao cong WestSwamp hoac danh quai suong
    if "đầm lầy" in obj or "chao kính" in obj:
        if scene == "Riverbank_Chapter2":
            swamp_portal = find_portal_to(inters, "WestSwamp_Chapter2", scene, recent_cooldown, step)
            if swamp_portal:
                return route_to_riverbank_target(swamp_portal, px, inters, scene, recent_cooldown, step, "Tiến vào Đầm Lầy Bờ Tây")
        if enemies:
            return {"observation": f"Thanh tẩy {len(enemies)} quái Đầm Lầy", "bugs": [], "thought": "Chiến đấu thanh tẩy quái sương tìm Chao Kính", "action": {"action": "fight_nearby_enemies", "duration": 8.0}}

    # =========================================================================
    # 6. NHIEM VU CHUONG 3 (CHO DEM DAU TIEN)
    # =========================================================================
    if market_active:
        cust = find_matching_interactable(inters, ["phục vụ", "khách", "customer", "spot"], scene, interacted_set, recent_cooldown, step, only_kinds=["customer"])
        if cust:
            return {"observation": f"Khách Chợ Đêm đang chờ: {cust['name']}", "bugs": [], "thought": "Phục vụ khách hàng Chợ Đêm", "action": {"action": "walk_to_and_interact", "targetName": cust["name"]}}

    if "ngủ qua ngày 3" in obj or "về giường ngủ" in obj:
        return {"observation": "Đã đủ 5/5 món Chợ Đêm -> cần ngủ qua Ngày 3", "bugs": [], "thought": "Về giường ngủ qua Ngày 3 dựng gian hàng", "action": {"action": "go_sleep"}}

    if "7 gian hàng" in obj or "kỷ vật" in obj:
        ks = find_matching_interactable(inters, ["kỷ vật", "gian hàng", "keepsake", "stall", "trò chuyện", "nhận"], scene, interacted_set, recent_cooldown, step, allow_reinteract=False, only_kinds=["keepsake"])
        if ks:
            return route_to_riverbank_target(ks, px, inters, scene, recent_cooldown, step, f"Ghé gian hàng nhận Kỷ Vật ({ks['name']})")

    if "cúc sông" in obj and scene == "Riverbank_Chapter2" and parse_inv_count(inv, "item_river_daisy") < 4:
        daisy = find_matching_interactable(inters, ["cúc sông", "daisy"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if daisy:
            return route_to_riverbank_target(daisy, px, inters, scene, recent_cooldown, step, "Hái Hoa Cúc Sông ven bờ")

    if "bàn chuẩn bị" in obj and scene == "MoonpetalValley_MVP":
        wb = find_matching_interactable(inters, ["bàn chuẩn bị", "workbench"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if wb:
            return {"observation": "Mở Bàn Chuẩn Bị Chợ Đêm", "bugs": [], "thought": "Tới Bàn Chuẩn Bị chế biến món Chợ Đêm", "action": {"action": "walk_to_and_interact", "targetName": wb["name"]}}

    if "khai mạc chợ đêm" in obj and scene == "Riverbank_Chapter2":
        st = find_matching_interactable(inters, ["khai mạc", "chợ đêm", "market", "đầu cầu"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if st:
            return route_to_riverbank_target(st, px, inters, scene, recent_cooldown, step, "Khai mạc Chợ Đêm trên cầu Bờ Sông")

    # =========================================================================
    # 7. NHIEM VU CHUONG 4 (RUNG THI THAM & HANH LANG GUONG DA)
    # =========================================================================
    if "mảnh bạc sương" in obj or "cụm tinh thể" in obj:
        shards = parse_inv_count(inv, "item_silver_mist_shard")
        if shards >= 5:
            forge = find_matching_interactable(inters, ["lò", "rèn", "forge", "bach"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
            if forge:
                return {"observation": f"Đã đủ {shards}/5 Mảnh Bạc Sương!", "bugs": [], "thought": "Tới Lò Ông Bach rèn Liềm Ánh Trăng Bạc", "action": {"action": "walk_to_and_interact", "targetName": forge["name"]}}
        elif enemies:
            return {"observation": f"Thu thập Mảnh Bạc Sương ({shards}/5)", "bugs": [], "thought": "Chém vỡ Cụm Tinh Thể & diệt quái Rừng Sương Cổ", "action": {"action": "fight_nearby_enemies", "duration": 8.0}}

    if "phù điêu" in obj:
        rel = find_matching_interactable(inters, ["phù điêu", "relief"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if rel:
            return {"observation": "Đọc Phù Điêu Cổ", "bugs": [], "thought": "Đọc Phù Điêu Cổ đầu Hành Lang Gương Đá", "action": {"action": "walk_to_and_interact", "targetName": rel["name"]}}

    if "gương đá" in obj:
        # Chi xoay nhung Guong Da CHUA thang hang (aligned == False)!
        for it in inters:
            if it.get("kind") == "mirror" and not it.get("aligned", False):
                return {"observation": f"Gương {it['name']} chưa thẳng hàng", "bugs": [], "thought": f"Xoay {it['name']} dẫn tia ánh trăng", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}

    if "bia đá evelyn" in obj or "cây ánh trăng hóa đá" in obj:
        ev = find_matching_interactable(inters, ["bia đá", "evelyn", "cây", "lumi", "linh", "bach"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if ev:
            return {"observation": f"Tương tác {ev['name']}", "bugs": [], "thought": "Chạm Bia Đá Evelyn / trò chuyện dưới Cây Hóa Đá", "action": {"action": "walk_to_and_interact", "targetName": ev["name"]}}

    # =========================================================================
    # 8. NHIEM VU CHUONG 5 (DINH SUONG MU & BOSS MIST WARDEN)
    # =========================================================================
    if "cất liềm" in obj:
        chair = find_matching_interactable(inters, ["ghế đá", "chair"], scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
        if prev_res == "sickle_sheathed" and chair:
            return {"observation": "Đã cất Liềm -> ngồi xuống Ghế Đá Hai Chỗ", "bugs": [], "thought": "Ngồi xuống Chiếc Ghế Đá Hai Chỗ", "action": {"action": "walk_to_and_interact", "targetName": chair["name"]}}
        return {"observation": "Cất Liềm Ánh Trăng trước khi ngồi ghế", "bugs": [], "thought": "Giữ [Q] cất Liềm Ánh Trăng", "action": {"action": "sheathe_chair"}}

    if "dư âm cô độc" in obj:
        echo = find_matching_interactable(inters, ["dư âm", "echo", "xoa dịu"], scene, interacted_set, recent_cooldown, step, only_kinds=["echo"])
        if echo:
            return {"observation": f"Xoa dịu {echo['name']}", "bugs": [], "thought": "Xoa dịu mảnh Dư Âm cô độc của Mist Warden", "action": {"action": "walk_to_and_interact", "targetName": echo["name"]}}

    if any(k in obj for k in ["mist warden", "đánh tan", "phá giáp rễ"]):
        # Uu tien xoay guong chua khoa truoc, roi danh boss
        for it in inters:
            if it.get("kind") == "mirror" and not it.get("aligned", False):
                return {"observation": f"Lái tia ánh trăng từ {it['name']}", "bugs": [], "thought": f"Xoay {it['name']} phá Giáp Rễ Boss", "action": {"action": "walk_to_and_interact", "targetName": it["name"]}}
        if enemies:
            return {"observation": "Đối đầu Boss Mist Warden", "bugs": [], "thought": "Tấn công Boss Mist Warden & tự hồi máu", "action": {"action": "fight_nearby_enemies", "duration": 8.0}}

    # Nhom quy tac chung con lai (Linh, Tiem Banh, Lua Trai, Bon Hoa Coi Nguon, Cay Anh Trang...)
    generic_rules = [
        (["gặp linh", "quảng trường", "linh"], ["linh"]),
        (["tiệm bánh", "lò bánh"], ["lò bánh", "echo", "hana"]),
        (["bếp lửa", "lửa trại"], ["linh", "bach", "lửa"]),
        (["bồn hoa cội nguồn"], ["cội nguồn", "origin"]),
        (["4 cánh hoa", "hốc cây ánh trăng"], ["cây ánh trăng", "mothertree", "tree"]),
        (["lắng nghe lumi"], ["lumi", "signal"]),
    ]
    for triggers, kws in generic_rules:
        if any(t in obj for t in triggers):
            it = find_matching_interactable(inters, kws, scene, interacted_set, recent_cooldown, step, exclude_kinds=["portal", "ferry", "sleep"])
            if it:
                return route_to_riverbank_target(it, px, inters, scene, recent_cooldown, step, f"Thực hiện nhiệm vụ: {it['name']}")

    # =========================================================================
    # 9. FALLBACK AN TOAN: TUYET DOI BO QUA PORTAL, FERRY, SLEEP, GIENG, KE HAT!
    # =========================================================================
    for it in inters:
        kind = it.get("kind", "prop")
        if kind in ("portal", "ferry", "sleep"):
            continue
        key = f"{scene}::{it['name']}"
        if key in interacted_set:
            continue
        lbl = (it.get("prompt") or "").lower()
        if any(skip in lbl for skip in ["đi ngủ", "múc nước", "hạt giống dự phòng", "đò ngang", "sang ", "về làng"]):
            continue
        if it.get("dist", 99) <= 35.0:
            return route_to_riverbank_target(it, px, inters, scene, recent_cooldown, step, f"Khám phá vật thể: {it['name']}")

    # Chi chuyen chuong bang preset khi da hoan thanh chuong hoac thuc su khong con gi lam sau 28 buoc
    if ("hoàn thành chương" in obj or "lễ trao hạt mùa xuân mới" in obj or objective_stall_steps >= 28) and chapter_idx + 1 < len(chapter_order):
        nxt = chapter_order[chapter_idx + 1]
        return {
            "observation": f"Hoàn tất khu vực {scene}",
            "bugs": [],
            "thought": f"Chuyển sang chương tiếp theo: {nxt}",
            "action": {"action": "load_chapter", "chapter": nxt},
        }

    return {
        "observation": "Chờ cập nhật trạng thái nhiệm vụ",
        "bugs": [],
        "thought": "Đợi 1s rồi đọc lại mục tiêu",
        "action": {"action": "wait", "duration": 1.0},
    }

def write_report(bugs, steps_log, backend_name, start_time):
    os.makedirs(REPORT_DIR, exist_ok=True)
    report_path = os.path.join(REPORT_DIR, "ai_qa_bug_report.md")
    elapsed = time.time() - start_time
    lines = [
        "# Moonpetal Valley — Báo Cáo Local AI QA Agent v3 (Brain + Hands)",
        "",
        f"- **Thời điểm:** {datetime.datetime.now().strftime('%Y-%m-%d %H:%M:%S')}",
        f"- **Chế độ AI:** `{backend_name}`",
        f"- **Tổng số bước đã chơi:** {len(steps_log)}",
        f"- **Thời gian chạy:** {elapsed:.1f}s",
        f"- **Tổng số lỗi phát hiện:** {len(bugs)}",
        "",
        "## 1. Danh Sách Lỗi Phát Hiện Được",
    ]
    if not bugs:
        lines.append("- Chưa phát hiện lỗi nào trong phiên chơi này.")
    else:
        for idx, b in enumerate(bugs, 1):
            lines.append(f"### #{idx} [{b['severity']}] [{b['category']}] {b['title']}")
            lines.append(f"- **Scene:** `{b['scene']}` | **Tọa độ Wen:** `({b['x']}, {b['y']})` | **Bước:** #{b['step']}")
            lines.append(f"- **Mô tả:** {b['description']}")
            if b.get("screenshot"):
                lines.append(f"- **Ảnh chụp:** `{b['screenshot']}`")
            lines.append("")

    lines.append("## 2. Nhật Ký Hành Trình AI Đã Chơi")
    lines.append("| Bước | Scene | Tọa độ | Hành động | Kết quả |")
    lines.append("|---|---|---|---|---|")
    for s in steps_log:
        lines.append(f"| {s['step']} | {s['scene']} | ({s['x']}, {s['y']}) | `{s['action']}` | {s['result']} |")

    with open(report_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    return report_path


def main():
    parser = argparse.ArgumentParser(description="Moonpetal Valley Smart AI Player v3 (Brain + Hands)")
    parser.add_argument("--backend", choices=["gemini", "autopilot"], default="gemini")
    parser.add_argument("--model", default="gemini-3.5-flash-lite")
    parser.add_argument("--api-key", default=os.environ.get("GEMINI_API_KEY", ""))
    parser.add_argument("--steps", type=int, default=80)
    parser.add_argument("--min-gemini-interval", type=float, default=4.5, help="Giu toi da ~13 RPM cho Gemini Free")
    args = parser.parse_args()

    if args.backend == "gemini" and not args.api_key:
        print("[WARN] Khong co GEMINI_API_KEY -> tu dong chuyen sang che do --backend autopilot (0 API key)!")
        args.backend = "autopilot"

    os.makedirs(SHOT_DIR, exist_ok=True)
    print(f"[AI v3] Dang ket noi toi Unity LocalAiPlaytestBridge ({BRIDGE_URL})...")
    try:
        health = http_get_json("/health")
        print(f"[AI v3] Ket noi thanh cong! Bridge={health.get('version')} | Scene={health.get('scene')}")
    except Exception as ex:
        print(f"[ERROR] Khong ket noi duoc toi Unity! Hay bam PLAY trong Unity. ({ex})")
        sys.exit(1)

    bugs = []
    seen_bug_keys = set()
    steps_log = []
    history = []
    interacted_set = set()
    recent_cooldown = {}
    last_objective = ""
    objective_stall_steps = 0
    chapter_order = ["ch1", "ch2", "ch2_swamp", "ch4", "ch4_flashback", "ch5"]
    chapter_idx = 0
    scene_steps = 0
    last_gemini_call_ts = 0.0
    start_time = time.time()

    def record_bug(step, state, severity, category, title, desc, jpg_bytes):
        key = f"{state.get('scene')}::{category}::{title.strip().lower()[:60]}"
        if key in seen_bug_keys:
            return
        seen_bug_keys.add(key)
        shot_rel = ""
        if jpg_bytes:
            fname = f"bug_{len(bugs)+1:03d}_step{step:03d}_{state.get('scene','unknown')}.jpg"
            with open(os.path.join(SHOT_DIR, fname), "wb") as f:
                f.write(jpg_bytes)
            shot_rel = f"screenshots/{fname}"
        p = state.get("playerPos") or {"x": 0, "y": 0}
        bugs.append({
            "step": step,
            "scene": state.get("scene", "?"),
            "x": p.get("x", 0),
            "y": p.get("y", 0),
            "severity": severity,
            "category": category,
            "title": title,
            "description": desc,
            "screenshot": shot_rel,
        })
        print(f"  [!!! BUG #{len(bugs)}] [{severity}][{category}] {title}")

    try:
        for step in range(1, args.steps + 1):
            # 1. Cho ky nang Macro (di A*, don co, danh quai) hoan tat truoc khi quyet dinh buoc moi
            state = http_get_json("/state")
            wait_busy = 0.0
            while state.get("isBusy") and wait_busy < 16.0:
                time.sleep(0.4)
                wait_busy += 0.4
                state = http_get_json("/state")

            jpg_bytes = b""
            try:
                jpg_bytes = http_get_bytes("/screenshot")
            except Exception:
                pass

            # 2. Tu dong ghi nhan loi tu Unity engine
            for err in state.get("recentErrors") or []:
                record_bug(step, state, "CRITICAL", "CODE", "Unity Runtime Error / Exception", err, jpg_bytes)

            if state.get("lastSkillUnreachable"):
                record_bug(
                    step, state, "HIGH", "DESIGN",
                    f"Vật thể không thể tiếp cận bằng A*: {state.get('lastSkillResult')}",
                    "Thuật toán A* không tìm được đường đi tới mục tiêu (có thể bị tường/collider chặn kín).",
                    jpg_bytes,
                )
            elif state.get("lastSkillStuck"):
                blk = state.get("lastBlockedBy") or "Unknown"
                record_bug(
                    step, state, "MEDIUM", "DESIGN",
                    f"Wen bị kẹt collider '{blk}' khi đang chạy A*",
                    f"Kết quả kỹ năng trước: {state.get('lastSkillResult')}",
                    jpg_bytes,
                )

            cur_scene = state.get("scene", "")
            cur_obj = (state.get("objective") or "").strip()
            if cur_obj and cur_obj != last_objective:
                # Moi khi doi nhiem vu -> reset interacted_set de Wen co the quay lai gap NPC/vat the!
                interacted_set.clear()
                recent_cooldown.clear()
                last_objective = cur_obj
                objective_stall_steps = 0
                short_obj = cur_obj.replace("<b>", "").replace("</b>", "").replace("\n", " | ")
                print(f"  [QUEST UPDATE] {short_obj[:110]}")
            else:
                objective_stall_steps += 1
            scene_interacted = [k.split("::", 1)[1] for k in interacted_set if k.startswith(cur_scene + "::")]

            # 3. Ra quyet dinh (Routine dialogue -> xu ly nhanh local; Quyet dinh lon -> Gemini Vision / Autopilot)
            if args.backend == "gemini" and not state.get("isIntroPlaying"):
                # Giu nhip goi Gemini duoi 15 RPM an toan 100%
                since_last = time.time() - last_gemini_call_ts
                if since_last < args.min_gemini_interval:
                    time.sleep(args.min_gemini_interval - since_last)
                try:
                    last_gemini_call_ts = time.time()
                    hist_text = "\n".join(history[-8:]) if history else "(Mới bắt đầu)"
                    decision = call_gemini_vision(args.api_key, args.model, state, jpg_bytes, hist_text, scene_interacted)
                except Exception as ex:
                    err_str = str(ex)
                    if "429" in err_str:
                        print(f"[Step {step}] Gemini 429 rate-limit -> nghi 12s roi chay tiep...")
                        time.sleep(12.0)
                        continue
                    print(f"[Step {step}] Loi Gemini ({err_str[:120]}) -> dung Autopilot buoc nay.")
                    decision = autopilot_decide(state, interacted_set, recent_cooldown, step, objective_stall_steps, chapter_order, chapter_idx)
            else:
                decision = autopilot_decide(state, interacted_set, recent_cooldown, step, objective_stall_steps, chapter_order, chapter_idx)

            for b in decision.get("bugs") or []:
                record_bug(
                    step, state,
                    b.get("severity", "MEDIUM"),
                    b.get("category", "DESIGN"),
                    b.get("title", "Lỗi AI phát hiện"),
                    b.get("description", ""),
                    jpg_bytes,
                )

            act = decision.get("action") or {"action": "wait", "duration": 1.0}
            act_name = act.get("action", "wait")
            thought = decision.get("thought", "")
            p = state.get("playerPos") or {"x": 0, "y": 0}

            prev_res = state.get("lastSkillResult", "")
            sta_s = f"{state.get('stamina','?')}/{state.get('maxStamina','?')}"
            print(f"[Step {step:03d}/{args.steps}] {cur_scene} ({p['x']},{p['y']}) STA:{sta_s} [prev:{prev_res}] -> {act_name} | {thought[:75]}")

            if act_name == "load_chapter":
                scene_steps = 0
                if act.get("chapter") in chapter_order:
                    chapter_idx = chapter_order.index(act.get("chapter"))
            else:
                scene_steps += 1

            res = {"ok": True, "msg": "ok"}
            if act_name == "wait":
                time.sleep(min(3.0, max(0.3, float(act.get("duration", 1.0)))))
            else:
                try:
                    res = http_post_json("/action", act)
                    if act_name == "walk_to_and_interact" and act.get("targetName"):
                        tkey = f"{cur_scene}::{act['targetName']}"
                        interacted_set.add(tkey)
                        recent_cooldown[tkey] = step
                except Exception as ex:
                    res = {"ok": False, "msg": str(ex)}

            history.append(f"#{step} [{cur_scene}] {act_name} ({act.get('targetName') or act.get('nodeType') or ''}) -> {state.get('lastSkillResult')}")
            steps_log.append({
                "step": step,
                "scene": cur_scene,
                "x": p.get("x", 0),
                "y": p.get("y", 0),
                "action": f"{act_name} {act.get('targetName') or act.get('nodeType') or ''}".strip(),
                "result": res.get("msg", "ok"),
            })

            write_report(bugs, steps_log, f"{args.backend}:{args.model}", start_time)
            time.sleep(0.35)

    except KeyboardInterrupt:
        print("\n[AI v3] Da dung theo yeu cau (Ctrl+C).")

    report_path = write_report(bugs, steps_log, f"{args.backend}:{args.model}", start_time)
    print("\n" + "=" * 68)
    print(f"HOAN TAT AI PLAYER v3! Tong bug phat hien: {len(bugs)}")
    print(f"Bao cao chi tiet: {report_path}")
    print("=" * 68)


if __name__ == "__main__":
    main()
