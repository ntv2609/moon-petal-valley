using System;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Inventory;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;

namespace MoonpetalValley.Narrative
{
    public class QuestManager : MonoBehaviour
    {
        public event Action<string> OnObjectiveTextChanged;
        public string CurrentObjectiveSummary { get; private set; } = "";

        private void OnEnable()
        {
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
            GameEventBus.OnItemChanged += HandleItemChanged;
            GameEventBus.OnSaveLoaded += HandleSaveLoaded_Step40;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
            GameEventBus.OnItemChanged -= HandleItemChanged;
            GameEventBus.OnSaveLoaded -= HandleSaveLoaded_Step40;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            RecomputeObjective();
        }

        private void HandleFlagChanged(string _, bool __) => RecomputeObjective();
        private void HandleItemChanged(string _, int __) => RecomputeObjective();
        private void HandleSceneLoaded(Scene _, LoadSceneMode __) => RecomputeObjective();

        public void RecomputeObjective()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            InventoryManager inv = GameRoot.Instance.Inventory;

            string text = f.HasFlag("flag_ch4_completed")
                ? ComputeChapter5Objective(f, inv)
                : (f.HasFlag("flag_ch3_completed")
                ? ComputeChapter4Objective(f, inv)
                : (f.HasFlag("flag_ch2_completed")
                    ? ComputeChapter3Objective(f, inv)
                    : (f.HasFlag("flag_nv1_completed")
                        ? ComputeChapter2Objective(f, inv)
                        : ComputeChapter1Objective(f, inv))));

            CurrentObjectiveSummary = text;
            OnObjectiveTextChanged?.Invoke(CurrentObjectiveSummary);
        }

        private static string ComputeChapter1Objective(StoryFlagManager f, InventoryManager inv)
        {
            if (!f.HasFlag("flag_intro_letter_read"))
            {
                return "<b>MỞ ĐẦU: Thư Của Bà</b>\n- Đọc bức thư trên Bàn Gỗ trong Nhà Kính [E]";
            }
            if (!f.HasFlag("flag_greenhouse_cleared"))
            {
                return "<b>MỞ ĐẦU: Dọn Nhà Kính</b>\n- Dùng Cuốc (1) hoặc Rìu (3) dọn 3 cụm cỏ/đá vụn";
            }
            if (!f.HasFlag("flag_lumi_awakened"))
            {
                return "<b>MỞ ĐẦU: Hạt Giống Ánh Trăng</b>\n- Mở Hộp Gỗ Của Bà [E] để đánh thức Lumi";
            }
            if (!f.HasFlag("flag_tutorial_done"))
            {
                return "<b>MỞ ĐẦU: Thử Nghiệm Đầu Tiên</b>\n- Gieo thử hạt tại Bồn Ươm Nhỏ trong Nhà Kính [E]";
            }
            if (!f.HasFlag("flag_met_bach_at_gate"))
            {
                return "<b>NHIỆM VỤ 1: Khu Vườn Bị Lãng Quên</b>\n- Ra Làng Chính, gặp Ông Bach ở cổng Vườn Phía Nam [E]";
            }
            if (!f.HasFlag("flag_garden_slimes_cleared"))
            {
                return "<b>NHIỆM VỤ 1: Thanh Tẩy Vườn Xưa</b>\n- Cầm Liềm Ánh Trăng (4) diệt 5 Bọt Sương Đen trong Vườn Ông Bach";
            }
            if (!f.HasFlag("flag_garden_bench_cleaned"))
            {
                return "<b>NHIỆM VỤ 1: Kỷ Niệm Cũ</b>\n- Bấm [E] lau sạch Chiếc Ghế Đôi Kỷ Niệm trong vườn";
            }
            if (!f.HasFlag("flag_hana_bread_done") || !f.HasFlag("flag_toby_cat_saved") || !f.HasFlag("flag_otis_mailbox_fixed"))
            {
                var sb = new StringBuilder();
                sb.AppendLine("<b>NHIỆM VỤ 1: Gom 3 Túi Hạt Di Sản</b>");
                if (!f.HasFlag("flag_hana_bread_done"))
                {
                    int barley = inv != null ? inv.GetItemCount("item_dew_barley") : 0;
                    sb.AppendLine("- Bà Hana: Giao 4 Lúa Mạch Sương Mai (" + barley + "/4)");
                }
                if (!f.HasFlag("flag_toby_cat_saved"))
                {
                    sb.AppendLine("- Cậu Bé Toby: Cứu mèo Miu ở Rìa Rừng Phía Đông");
                }
                if (!f.HasFlag("flag_otis_mailbox_fixed"))
                {
                    int wood = inv != null ? inv.GetItemCount("item_branch_wood") : 0;
                    sb.AppendLine("- Bác Otis: Sửa Hòm Thư bằng 10 Gỗ (" + wood + "/10)");
                }
                return sb.ToString().TrimEnd();
            }
            if (!f.HasFlag("flag_bach_letters_read"))
            {
                return "<b>NHIỆM VỤ 1: Lá Thư Muộn Màng</b>\n- Quay lại gặp Ông Bach đọc đủ 4 Trang Sổ Tay [E]";
            }
            return "<b>NHIỆM VỤ 1: Hoa Nở Lại Vườn Xưa</b>\n- Tới Bồn Hoa Trung Tâm Vườn, mở Khay Đóng Góp & Cùng Gieo Hạt [E]";
        }

        private static string ComputeChapter2Objective(StoryFlagManager f, InventoryManager inv)
        {
            string activeScene = SceneManager.GetActiveScene().name;

            if (!f.HasFlag(Chapter2StateManager.FlagSoloBridgeFailed))
            {
                if (activeScene != Chapter2StateManager.Chapter2SceneName)
                {
                    return "<b>CHƯƠNG 2: Ánh Đèn Bên Dòng Sông</b>\n- Đi lối biển chỉ dẫn rìa Tây-Nam Làng Chính sang Bờ Sông [E]";
                }
                return "<b>CHƯƠNG 2 (1/8): Nhịp Cầu Đứt Đoạn</b>\n- Tiến về phía Tây tới đầu cây cầu gãy kiểm tra";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagMetKael))
            {
                return "<b>CHƯƠNG 2 (2/8): Xưởng Mộc Bờ Đông</b>\n- Gặp Ông Kael ở Xưởng Gỗ Bờ Đông hỏi chuyện cây cầu [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagClue1Done))
            {
                return "<b>CHƯƠNG 2 (3/8): Điều Tra Bờ Đông (1/3)</b>\n- Ngồi Ghế Đá Bờ Sông chờ đến 18:30 [E]\n- Kiểm tra Phoi bào gỗ lim gần đầu cầu Đông [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagMetMara))
            {
                return "<b>CHƯƠNG 2 (4/8): Chuyến Đò Sang Bờ Tây</b>\n- Chèo Đò Ngang phía Nam sang Bờ Tây gặp Bà Mara [E]";
            }
            if (!f.HasFlag(Chapter2StateManager.FlagClue2Done))
            {
                return "<b>CHƯƠNG 2 (4/8): Điều Tra Bờ Tây (2/3)</b>\n- Kiểm tra Dấu ủng dính bùn gần mố cầu Tây vào ban đêm (18:30+) [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagClue3Done))
            {
                return "<b>CHƯƠNG 2 (5/8): Sổ Ghi Chép Năm Xưa (3/3)</b>\n- Quay về Bờ Đông kiểm tra Sổ ghi chép cũ của Bác Otis ban đêm [E]";
            }
            if (!f.HasFlag(Chapter2StateManager.FlagKaelGaveLantern))
            {
                return "<b>CHƯƠNG 2 (5/8): Khung Đèn Bão Cổ</b>\n- Gặp Ông Kael ở Bờ Đông nhận Khung Đồng Đèn Bão [E]";
            }
            if (!f.HasFlag(Chapter2StateManager.FlagSwampUnlocked))
            {
                return "<b>CHƯƠNG 2 (5/8): Ngọn Lửa Phá Sương</b>\n- Sang Bờ Tây nhờ Bà Mara châm Dầu Đèn Bão để mở lối vào Đầm Lầy [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagSwampCleared))
            {
                return "<b>CHƯƠNG 2 (6/8): Đầm Lầy Bờ Tây</b>\n- Tiến vào Đầm Lầy phía Bắc Bờ Tây, thanh tẩy quái sương tìm Chao Kính Đèn Bão";
            }
            if (!f.HasFlag(Chapter2StateManager.FlagEcho1Done))
            {
                return "<b>CHƯƠNG 2 (6/8): Dư Âm Đèn Bão</b>\n- Ghép đủ 2 nửa Đèn Bão, dùng Ánh Soi xem Dư Âm quá khứ [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagEcho2Done))
            {
                return "<b>CHƯƠNG 2 (7/8): Dư Âm Đêm Bão</b>\n- Quay về mố cầu gãy Bờ Sông dùng Ánh Soi xem sự thật đêm bão 3 năm trước [E]";
            }

            if (!f.HasFlag(Chapter2StateManager.FlagRelayAgreed))
            {
                return "<b>CHƯƠNG 2 (8/8): Lời Hẹn Nối Cầu</b>\n- Gặp Ông Kael ở Bờ Đông thống nhất kế hoạch Đêm Chuyền Đèn [E]";
            }
            if (!f.HasFlag(Chapter2StateManager.FlagCh2Completed))
            {
                return "<b>CHƯƠNG 2 (8/8): Đêm Chuyền Đèn</b>\n- Ra đầu cầu Bờ Đông lúc 18:30 bắt đầu Đêm Chuyền Đèn nối cầu [E]";
            }

            return "<b>HOÀN THÀNH CHƯƠNG 2!</b>\n- Đã nhận Cánh Hoa Gắn Kết & nối thông hai bờ sông.\n- Sẵn sàng cho Chương 3: Chợ Đêm Đầu Tiên!";
        }

        private static string ComputeChapter3Objective(StoryFlagManager f, InventoryManager inv)
        {
            string activeScene = SceneManager.GetActiveScene().name;
            bool inVillage = activeScene == Chapter2StateManager.MainVillageSceneName;
            bool inRiver = activeScene == Chapter2StateManager.Chapter2SceneName;

            if (f.HasFlag("flag_ch3_market_done"))
            {
                int ks = MoonpetalValley.Chapter3.Chapter3StateManager.Instance != null
                    ? MoonpetalValley.Chapter3.Chapter3StateManager.Instance.CollectedKeepsakeCount : 0;
                if (!inRiver)
                {
                    return "<b>CHƯƠNG 3 (5/6): Mười Đôi Tay (" + ks + "/7 Kỷ Vật)</b>\n- Sang Bờ Sông (lối Tây-Nam Làng Chính) ghé 7 gian hàng nhận Kỷ Vật [E]";
                }
                if (ks < 7)
                {
                    return "<b>CHƯƠNG 3 (5/6): Mười Đôi Tay (" + ks + "/7 Kỷ Vật)</b>\n- Ghé 7 gian hàng hai bên cầu nhận Kỷ Vật [E] (Bấm [K] mở Sổ Kỷ Vật)";
                }
                return "<b>CHƯƠNG 3 (5/6): Cao Trào Sương Dâng</b>\n- Đã đủ 7/7 Kỷ Vật! Hoàn tất phân đoạn Cao Trào trên cầu Bờ Sông";
            }

            if (f.HasFlag("flag_ch3_stalls_built_day3"))
            {
                if (!inRiver)
                {
                    return "<b>CHƯƠNG 3 (4/6): Khai Hội Chợ Đêm</b>\n- Đi lối Tây-Nam Làng Chính sang Bờ Sông để mở Chợ Đêm trên cầu";
                }
                return "<b>CHƯƠNG 3 (4/6): Khai Hội Chợ Đêm</b>\n- Tới đầu cầu Bờ Đông vào chiều tối (18:30+) bấm [E] khai mạc Chợ Đêm";
            }

            if (!f.HasFlag("flag_ch3_started"))
            {
                if (!inVillage)
                {
                    return "<b>CHƯƠNG 3 (1/6): Vị Khách Qua Cầu</b>\n- Quay về Làng Chính gặp Linh ở Quảng Trường [E] để bắt đầu Chợ Đêm";
                }
                return "<b>CHƯƠNG 3 (1/6): Vị Khách Qua Cầu</b>\n- Gặp Linh ở Quảng Trường Làng Chính (phía Đông đài phun nước) [E]";
            }

            if (!f.HasFlag("flag_ch3_hana_echo_done"))
            {
                if (!inVillage)
                {
                    return "<b>CHƯƠNG 3 (2/6): Lò Bánh Năm Xưa</b>\n- Quay về Làng Chính, tới Tiệm Bánh Bà Hana soi Dư Âm Lò Bánh [E]";
                }
                return "<b>CHƯƠNG 3 (2/6): Lò Bánh Năm Xưa</b>\n- Tới trước Tiệm Bánh Bà Hana (Tây-Bắc quảng trường) soi Dư Âm Lò Bánh [E]";
            }

            int crafted = MoonpetalValley.Chapter3.Chapter3StateManager.Instance != null
                ? MoonpetalValley.Chapter3.Chapter3StateManager.Instance.TotalCraftedItems : 0;
            int dayNum = MoonpetalValley.Chapter3.Chapter3StateManager.Instance != null
                ? Mathf.Max(1, MoonpetalValley.Chapter3.Chapter3StateManager.Instance.CurrentPrepDayNumber) : 1;

            if (crafted >= 5 && dayNum < 3)
            {
                return "<b>CHƯƠNG 3 (3/6): Chờ Sáng Ngày 3 (" + crafted + "/5 món)</b>\n- Đã chuẩn bị đủ hàng! Về Giường ngủ qua Ngày 3 để dựng 7 gian hàng Chợ Đêm";
            }

            int daisyCount = inv != null ? inv.GetItemCount("item_river_daisy") : 0;
            if (inRiver)
            {
                return "<b>CHƯƠNG 3 (3/6): Chuẩn Bị Ngày " + dayNum + "/3 (" + crafted + "/5 món)</b>\n- Hái Hoa Cúc Sông ven bờ (đang có " + daisyCount + ") rồi về Làng Chính chế biến tại Bàn Chuẩn Bị [E]";
            }
            return "<b>CHƯƠNG 3 (3/6): Chuẩn Bị Ngày " + dayNum + "/3 (" + crafted + "/5 món)</b>\n- Chế biến tại Bàn Chuẩn Bị Chợ Đêm (Nam quảng trường) [E] hoặc sang Bờ Sông hái thêm Cúc Sông";
        }

        private static string ComputeChapter4Objective(StoryFlagManager f, InventoryManager inv)
        {
            string activeScene = SceneManager.GetActiveScene().name;
            bool inForest = activeScene == Chapter4StateManager.NorthForestSceneName;
            bool inFlashback = activeScene == Chapter4StateManager.FlashbackSceneName;

            if (f.HasFlag(Chapter4StateManager.FlagCh4Completed))
            {
                return "<b>HOÀN THÀNH CHƯƠNG 4!</b>\n- Đã nhận Cánh Hoa Ký Ức & mở lối lên Đỉnh Sương Mù (Chương 5).";
            }

            if (inFlashback)
            {
                return "<b>HỒI TƯỞNG: Mười Đêm Đầu Tiên</b>\n- Giữ ấm bên bếp lửa & gieo hạt chăm khu vườn hoang của Evelyn [E]";
            }

            if (!f.HasFlag(Chapter4StateManager.FlagCh4Started))
            {
                if (activeScene == Chapter2StateManager.Chapter2SceneName)
                {
                    return "<b>CHƯƠNG 4 (1/6): Rừng Thì Thầm</b>\n- Tới Biển Chỉ Đường Rừng Phía Bắc (rìa Đông-Bắc Bờ Sông) bấm [E] tiến vào Rừng Thì Thầm";
                }
                return "<b>CHƯƠNG 4 (1/6): Rừng Thì Thầm</b>\n- Sang Bờ Sông và tới rìa Đông-Bắc kiểm tra Biển Chỉ Đường Rừng Phía Bắc [E]";
            }

            if (!inForest)
            {
                return "<b>CHƯƠNG 4: Rừng Thì Thầm</b>\n- Quay lại Rừng Thì Thầm qua lối rìa Đông-Bắc Bờ Sông [E]";
            }

            if (!f.HasFlag(Chapter4StateManager.FlagCh4MetLinhForest))
            {
                return "<b>CHƯƠNG 4 (2/6): Trại Bìa Rừng Bắc</b>\n- Gặp Linh và Ông Bach bên bếp lửa ở Bìa Rừng Phía Bắc [E]";
            }

            if (!f.HasFlag(Chapter4StateManager.FlagCh4SilverSickleForged))
            {
                int shards = inv != null ? inv.GetItemCount("item_silver_mist_shard") : 0;
                return "<b>CHƯƠNG 4 (3/6): Liềm Ánh Trăng Bạc</b>\n- Chém vỡ 5 Cụm Tinh Thể lấy Mảnh Bạc Sương (" + shards + "/5) ở Rừng Sương Cổ và rèn Liềm Bạc tại Lò Ông Bach [E]";
            }

            if (!f.HasFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved))
            {
                bool readGrand = f.HasFlag(Chapter4StateManager.FlagCh4Relief1Read);
                return "<b>CHƯƠNG 4 (4/6): Hành Lang Gương Đá</b>\n- " + (readGrand ? "Xoay Gương Đá [E] dẫn tia ánh trăng mở Cổng Đá phía Bắc" : "Đọc Phù Điêu Cổ ở đầu hành lang [E] và giải bí ẩn Gương Đá");
            }

            if (!f.HasFlag(Chapter4StateManager.FlagCh4FlashbackDone))
            {
                return "<b>CHƯƠNG 4 (5/6): Cây Ánh Trăng Hóa Đá</b>\n- Tiến vào Trảng Cây Hóa Đá phía Bắc và chạm Bia Đá Evelyn dưới gốc cây [E]";
            }

            return "<b>CHƯƠNG 4 (6/6): Thân Phận Của Lumi</b>\n- Trò chuyện cùng Lumi, Linh và Ông Bach trước gốc Cây Ánh Trăng Hóa Đá";
        }

        private void HandleSaveLoaded_Step40()
        {
            RecomputeObjective();
        }
    
        private static string ComputeChapter5Objective(StoryFlagManager f, InventoryManager inv)
        {
            if (f.HasFlag("flag_ch5_completed"))
            {
                return "<b>HOÀN THÀNH: Lễ Trao Hạt Mùa Xuân Mới</b>\n- Cây Ánh Trăng đã hồi sinh! Tự do dạo quanh Thung Lũng hoặc chọn người ngồi cạnh mới";
            }
            if (f.HasFlag("flag_ch5_petal_shared"))
            {
                return "<b>KẾT THÚC: Lễ Trao Hạt Mùa Xuân Mới</b>\n- Đặt 4 Cánh Hoa vào hốc Cây Ánh Trăng [E]";
            }
            if (f.HasFlag("flag_ch5_chair_seated"))
            {
                return "<b>CHƯƠNG 5: Mười Đôi Tay</b>\n- Tiến tới Bồn Hoa Cội Nguồn [E] để gieo hạt đánh thức Cánh Hoa Sẻ Chia";
            }
            if (f.HasFlag("flag_ch5_boss_phase2_cleared"))
            {
                return "<b>CHƯƠNG 5: Chiếc Ghế Đá Hai Chỗ</b>\n- Giữ [Q] để cất Liềm Ánh Trăng, sau đó ngồi xuống ghế đá [E]";
            }
            if (f.HasFlag("flag_ch5_boss_phase1_cleared"))
            {
                return "<b>CHƯƠNG 5: Pha II - Vỡ Giáp</b>\n- Xoa dịu 3 mảnh Dư Âm cô độc [E] và đánh tan lớp sương của Mist Warden";
            }
            if (f.HasFlag("flag_ch5_allies_arrived"))
            {
                return "<b>CHƯƠNG 5: Pha I - Đồng Minh Giữ Gương</b>\n- Lái đủ 3 tia ánh trăng từ 3 Gương Đá [E] để phá Giáp Rễ";
            }
            if (f.HasFlag("flag_ch5_solo_intro_done"))
            {
                return "<b>CHƯƠNG 5: Gốc Rễ</b>\n- Tiến vào Tàn Tích Rừng Bắc đối đầu Mist Warden & thử xoay 3 Gương Đá [E]";
            }
            if (f.HasFlag("flag_ch5_started"))
            {
                return "<b>CHƯƠNG 5: Đỉnh Sương Mù</b>\n- Lắng nghe Lumi và tiến lên phía Bắc Tàn Tích Gốc Rễ";
            }
            return "<b>CHƯƠNG 5: Đỉnh Sương Mù</b>\n- Qua Cổng Bắc Rừng Thì Thầm để lên Đỉnh Sương Mù";
        }

}
}
