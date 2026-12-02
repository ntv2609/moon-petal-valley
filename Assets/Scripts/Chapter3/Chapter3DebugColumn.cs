using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;

namespace MoonpetalValley.Chapter3
{
    public class Chapter3DebugColumn : MonoBehaviour
    {
        [SerializeField] private GameObject debugPanelRoot;
        [SerializeField] private TMP_FontAsset vnFont;

        private GameObject _colRoot;

        private void Start()
        {
            BuildColumn();
        }

        private void BuildColumn()
        {
            if (debugPanelRoot == null) return;
            Transform old = debugPanelRoot.transform.Find("DebugCh3SideColumn");
            if (old != null) Destroy(old.gameObject);

            GameObject col = new GameObject("DebugCh3SideColumn",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
            col.transform.SetParent(debugPanelRoot.transform, false);
            _colRoot = col;

            col.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rt = col.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(384f, 0f);
            rt.sizeDelta = new Vector2(340f, 420f);

            col.GetComponent<Image>().color = new Color(0.11f, 0.08f, 0.14f, 0.94f);
            VerticalLayoutGroup vlg = col.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = col.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = vnFont != null ? vnFont : TMP_Settings.defaultFontAsset;
            GameObject hdr = new GameObject("Ch3Header", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            hdr.transform.SetParent(col.transform, false);
            TextMeshProUGUI ht = hdr.GetComponent<TextMeshProUGUI>();
            ht.text = "<b>DEBUG CHƯƠNG 3 (CHỢ ĐÊM & KỶ VẬT)</b>";
            ht.font = font;
            ht.fontSize = 14.5f;
            ht.color = new Color(1f, 0.85f, 0.45f, 1f);
            hdr.GetComponent<LayoutElement>().preferredHeight = 24f;

            Color cTeal = new Color(0.14f, 0.44f, 0.38f, 1f);
            Color cAmber = new Color(0.52f, 0.34f, 0.14f, 1f);
            Color cGold = new Color(0.56f, 0.42f, 0.12f, 1f);
            Color cPurple = new Color(0.42f, 0.22f, 0.54f, 1f);

            AddBtn(col.transform, font, "C3-1: Bắt Đầu Ch3 (Gặp Linh & Lò Bánh)", cTeal, OnClickStartCh3Prep);
            AddBtn(col.transform, font, "C3-2: Dựng Xong 7 Quầy (Ngày 3)", cAmber, OnClickDay3StallsReady);
            AddBtn(col.transform, font, "C3-3: Vào Ngay Chợ Đêm (100s Service)", cGold, OnClickStartMarketNow);
            AddBtn(col.transform, font, "C3-4: Xong Chợ Đêm -> Nhận 7 Kỷ Vật", cPurple, OnClickFinishMarketToTenHands);
            AddBtn(col.transform, font, "C3-5: Nhận Nhanh 6/7 Kỷ Vật (Còn Mara)", cPurple, OnClickCollectSixKeepsakes);
            AddBtn(col.transform, font, "C3-6: Chạy Ngay Cao Trào Sương Dâng", cGold, OnClickTriggerClimaxNow);
            AddBtn(col.transform, font, "Mở Sổ Kỷ Vật [K]", cTeal, () =>
            {
                if (KeepsakeBookUIView.Instance != null) KeepsakeBookUIView.Instance.Open(null);
            });
            AddBtn(col.transform, font, "Cấp Đủ Đồ Chế Tác Chợ Đêm", cTeal, OnClickGiveCh3Kit);
        }

        private void OnClickStartCh3Prep()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter2Complete();
            int curDay = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 1;
            StoryProgressionPresets.ClearAllChapter3State(curDay, 0);
            if (GameRoot.Instance.Time != null) GameRoot.Instance.Time.SetHour(9.0f);
            EnsureSceneAndSpawn(Chapter2StateManager.MainVillageSceneName, "Spawn_Village");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            GameEventBus.RaiseToastRequested("C3-1: Đã đồng bộ xong Ch1+Ch2! Gặp Linh ở Quảng Trường & soi Dư Âm Lò Bánh!");
        }

        private void OnClickDay3StallsReady()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter2Complete();
            int curDay = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 3;
            StoryProgressionPresets.ClearAllChapter3State(Mathf.Max(1, curDay - 2), 5);
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter3StateManager.FlagCh3Started, true);
            f.SetFlag(Chapter3StateManager.FlagCh3HanaEchoDone, true);
            f.SetFlag(Chapter3StateManager.FlagCh3WenExhaustedNight2, true);
            f.SetFlag(Chapter3StateManager.FlagCh3StallsBuiltDay3, true);
            if (GameRoot.Instance.Time != null) GameRoot.Instance.Time.SetHour(18.5f);
            if (Chapter3StateManager.Instance != null) Chapter3StateManager.Instance.SyncFromFlagsAndDay();
            EnsureSceneAndSpawn(Chapter2StateManager.Chapter2SceneName, "Spawn_BridgeEast");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            GameEventBus.RaiseToastRequested("C3-2: 7 gian hàng đã sẵn sàng! Ra đầu cầu Đông khai hội Chợ Đêm!");
        }

        private void OnClickStartMarketNow()
        {
            OnClickDay3StallsReady();
            if (SceneManager.GetActiveScene().name == Chapter2StateManager.Chapter2SceneName)
            {
                NightMarketServiceManager svc = UnityEngine.Object.FindAnyObjectByType<NightMarketServiceManager>();
                if (svc != null) svc.DebugStartServiceImmediate();
            }
        }

        private void OnClickFinishMarketToTenHands()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter2Complete();
            int curDay = GameRoot.Instance.Time != null ? GameRoot.Instance.Time.CurrentDay : 3;
            StoryProgressionPresets.ClearAllChapter3State(Mathf.Max(1, curDay - 2), 5);
            StoryFlagManager f = GameRoot.Instance.Flags;
            f.SetFlag(Chapter3StateManager.FlagCh3Started, true);
            f.SetFlag(Chapter3StateManager.FlagCh3HanaEchoDone, true);
            f.SetFlag(Chapter3StateManager.FlagCh3WenExhaustedNight2, true);
            f.SetFlag(Chapter3StateManager.FlagCh3StallsBuiltDay3, true);
            f.SetFlag(Chapter3StateManager.FlagCh3MarketDone, true);
            if (GameRoot.Instance.Time != null) GameRoot.Instance.Time.SetHour(21.0f);
            if (Chapter3StateManager.Instance != null) Chapter3StateManager.Instance.SyncFromFlagsAndDay();
            EnsureSceneAndSpawn(Chapter2StateManager.Chapter2SceneName, "Spawn_BridgeEast");
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            GameEventBus.RaiseToastRequested("C3-4: Chợ Đêm đã xong! Ghé 7 gian hàng nhận Kỷ Vật (0/7)!");
        }

        private void OnClickCollectSixKeepsakes()
        {
            OnClickFinishMarketToTenHands();
            Chapter3StateManager st = Chapter3StateManager.Instance;
            if (st == null) return;
            string[] six =
            {
                "ks_mini_hoe", "ks_wooden_spoon", "ks_glow_paper_fish",
                "ks_post_stamp", "ks_wood_spyglass", "ks_carpenter_pencil"
            };
            for (int i = 0; i < six.Length; i++) st.CollectKeepsake(six[i], false);
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            GameEventBus.RaiseToastRequested("C3-5: Đã nhận 6/7 Kỷ Vật! Qua Bờ Tây gặp Bà Mara nhận kỷ vật cuối!");
        }

        private void OnClickTriggerClimaxNow()
        {
            OnClickCollectSixKeepsakes();
            if (Chapter3StateManager.Instance != null)
                Chapter3StateManager.Instance.CollectKeepsake("ks_net_needle", false);
            if (SceneManager.GetActiveScene().name == Chapter2StateManager.Chapter2SceneName && Chapter3ClimaxController.Instance != null)
                Chapter3ClimaxController.Instance.DebugForceClimaxNow();
        }

        private void OnClickGiveCh3Kit()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            inv.AddItemById("item_river_daisy", 6, false);
            inv.AddItemById("item_dew_barley", 6, false);
            inv.AddItemById("item_dew_sap", 6, false);
            inv.AddItemById("item_branch_wood", 8, false);
            inv.AddItemById("item_starlight_dust", 4, false);
            inv.AddItemById("item_ch3_seed_cake", 2, false);
            inv.AddItemById("item_ch3_river_tea", 2, false);
            inv.AddItemById("item_ch3_paper_fish", 2, false);
            GameEventBus.RaiseToastRequested("Đã cấp đủ nguyên liệu & món Chợ Đêm Chương 3!");
        }

        private static void EnsureSceneAndSpawn(string sceneName, string spawnId)
        {
            if (SceneManager.GetActiveScene().name != sceneName)
            {
                if (Chapter2StateManager.Instance != null)
                    Chapter2StateManager.Instance.PendingSceneSpawnId = spawnId;
                SceneManager.LoadScene(sceneName);
                return;
            }
            if (!string.IsNullOrEmpty(spawnId) && WorldSpawnRegistry.Instance != null)
                WorldSpawnRegistry.Instance.TeleportPlayerTo(spawnId);
        }

        private static void AddBtn(Transform parent, TMP_FontAsset font, string label, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 30f);
            LayoutElement le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 30f;
            le.minHeight = 30f;
            go.GetComponent<Image>().color = bg;
            go.GetComponent<Button>().onClick.AddListener(onClick);

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);
            TextMeshProUGUI t = txtGo.GetComponent<TextMeshProUGUI>();
            t.text = label;
            t.font = font;
            t.fontSize = 13f;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Left;
        }
    }
}
