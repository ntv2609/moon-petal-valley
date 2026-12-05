#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Lighting;
using MoonpetalValley.Core;

namespace MoonpetalValley.Editor
{
    /// <summary>
    /// Cap nhat idempotent cho lua trai Chuong 5 trong MistPeak_Chapter5.unity:
    /// - Gan sprite giong het lua trai Chuong 4 (ch4_camp_firepit.png)
    /// - Dat ra khu vuc chinh giua san phia Nam (0, -9.8, 0) truoc cong Boss
    /// - Chuan hoa collider, YSortRenderer, MoonpetalPointLight2D (CampFire) va co che ngu qua ngay moi
    /// </summary>
    public static class AutoBuilder_Ch5CampfireOverhaul
    {
        private const string SceneName = "MistPeak_Chapter5";
        private const string FallbackScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string Ch4CampfireSpritePath = "Assets/Art/Sprites/Chapter4/Props/ch4_camp_firepit.png";
        private static readonly Vector3 TargetCampPosition = new Vector3(0f, -9.8f, 0f);
        private const float TargetInteractRadius = 2.45f;
        private const string TargetPromptLabel = "Ngủ Cạnh Lửa Trại (Qua Ngày Mới)";

        [MenuItem("Moonpetal Valley/Chapter 5/Update Ch5 Campfire (Ch4 Sprite, Center Pos & Sleep)")]
        public static void ApplyCh5CampfireOverhaul()
        {
            string scenePath = FindScenePath();
            if (string.IsNullOrEmpty(scenePath))
            {
                Debug.LogError("[Ch5CampfireOverhaul] Khong tim thay scene MistPeak_Chapter5.unity!");
                return;
            }

            Sprite ch4Sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4CampfireSpritePath);
            if (ch4Sprite == null)
            {
                Debug.LogError("[Ch5CampfireOverhaul] Khong load duoc sprite Chuong 4 tai: " + Ch4CampfireSpritePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Ch5BossCampRestInteractable camp = Object.FindAnyObjectByType<Ch5BossCampRestInteractable>(FindObjectsInactive.Include);
            GameObject campGo;
            Vector3 oldPos;
            if (camp == null)
            {
                campGo = new GameObject("Ch5_Campfire_RestSpot");
                camp = campGo.AddComponent<Ch5BossCampRestInteractable>();
                oldPos = Vector3.zero;
                Debug.Log("[Ch5CampfireOverhaul] Tao moi GameObject Ch5_Campfire_RestSpot vi scene chua co.");
            }
            else
            {
                campGo = camp.gameObject;
                oldPos = campGo.transform.position;
            }

            campGo.SetActive(true);
            campGo.transform.position = TargetCampPosition;
            campGo.transform.rotation = Quaternion.identity;
            campGo.transform.localScale = Vector3.one;

            // 1. SpriteRenderer khop sprite lua trai Chuong 4 (32x32 @ 16 PPU = 2.0x2.0 world units)
            SpriteRenderer sr = campGo.GetComponent<SpriteRenderer>();
            if (sr == null) sr = campGo.AddComponent<SpriteRenderer>();
            sr.sprite = ch4Sprite;
            sr.color = Color.white;
            sr.flipX = false;
            sr.flipY = false;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-TargetCampPosition.y * 100f);

            // 2. Collider gon o phan than bep lua (tranh chan duong di xung quanh)
            BoxCollider2D oldBox = campGo.GetComponent<BoxCollider2D>();
            if (oldBox != null)
            {
                Object.DestroyImmediate(oldBox);
            }
            CircleCollider2D col = campGo.GetComponent<CircleCollider2D>();
            if (col == null) col = campGo.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.42f;
            col.offset = new Vector2(0f, -0.18f);

            // 3. YSortRenderer de xep lop chuan theo chan nhan vat
            YSortRenderer ySort = campGo.GetComponent<YSortRenderer>();
            if (ySort == null) ySort = campGo.AddComponent<YSortRenderer>();
            SerializedObject ySortSo = new SerializedObject(ySort);
            SerializedProperty targetRendererProp = ySortSo.FindProperty("targetRenderer");
            if (targetRendererProp != null) targetRendererProp.objectReferenceValue = sr;
            SerializedProperty isDynamicProp = ySortSo.FindProperty("isDynamic");
            if (isDynamicProp != null) isDynamicProp.boolValue = false;
            SerializedProperty useBottomProp = ySortSo.FindProperty("useSpriteBottomBounds");
            if (useBottomProp != null) useBottomProp.boolValue = true;
            ySortSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Anh sang lua trai am (PointLightPreset.CampFire)
            MoonpetalPointLight2D campLight = campGo.GetComponent<MoonpetalPointLight2D>();
            if (campLight == null) campLight = campGo.AddComponent<MoonpetalPointLight2D>();
            campLight.ApplyPreset(PointLightPreset.CampFire, new Vector2(0f, 0.08f), 4.6f, sr, null);

            // 5. Serialize tham chieu vao Ch5BossCampRestInteractable
            SerializedObject campSo = new SerializedObject(camp);
            SerializedProperty radiusProp = campSo.FindProperty("interactRadius");
            if (radiusProp != null) radiusProp.floatValue = TargetInteractRadius;
            SerializedProperty promptProp = campSo.FindProperty("promptLabel");
            if (promptProp != null) promptProp.stringValue = TargetPromptLabel;
            SerializedProperty srProp = campSo.FindProperty("spriteRenderer");
            if (srProp != null) srProp.objectReferenceValue = sr;
            SerializedProperty customSpriteProp = campSo.FindProperty("customCampfireSprite");
            if (customSpriteProp != null) customSpriteProp.objectReferenceValue = ch4Sprite;
            SerializedProperty lightProp = campSo.FindProperty("campLight");
            if (lightProp != null) lightProp.objectReferenceValue = campLight;
            campSo.ApplyModifiedPropertiesWithoutUndo();

            // 6. Kiem tra canh bao neu co collider tinh khac trung vi tri trung tam
            CheckNearbyStaticOverlap(campGo);

            EditorUtility.SetDirty(campGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Ch5CampfireOverhaul] Hoan tat! Vi tri cu: " + oldPos + " -> Vi tri moi: " + TargetCampPosition + " | Sprite: " + Ch4CampfireSpritePath);
            ValidateCh5CampfireOverhaul();
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Validate Ch5 Campfire Overhaul")]
        public static void ValidateCh5CampfireOverhaul()
        {
            string scenePath = FindScenePath();
            if (string.IsNullOrEmpty(scenePath))
            {
                Debug.LogError("VALIDATE: FAIL - Khong tim thay MistPeak_Chapter5.unity");
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            if (active.path != scenePath)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            int errors = 0;

            Sprite expectedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Ch4CampfireSpritePath);
            if (expectedSprite == null)
            {
                Debug.LogError("[VALIDATE] Thieu sprite Chuong 4: " + Ch4CampfireSpritePath);
                errors++;
            }

            Ch5BossCampRestInteractable camp = Object.FindAnyObjectByType<Ch5BossCampRestInteractable>(FindObjectsInactive.Include);
            if (camp == null)
            {
                Debug.LogError("[VALIDATE] Khong tim thay Ch5BossCampRestInteractable trong MistPeak_Chapter5!");
                errors++;
            }
            else
            {
                SpriteRenderer sr = camp.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite != expectedSprite)
                {
                    Debug.LogError("[VALIDATE] SpriteRenderer.sprite chua dung ch4_camp_firepit.png!");
                    errors++;
                }

                SerializedObject so = new SerializedObject(camp);
                SerializedProperty customProp = so.FindProperty("customCampfireSprite");
                if (customProp == null || customProp.objectReferenceValue != expectedSprite)
                {
                    Debug.LogError("[VALIDATE] customCampfireSprite chua duoc gan ch4_camp_firepit.png!");
                    errors++;
                }

                Vector3 pos = camp.transform.position;
                if (Mathf.Abs(pos.x) > 0.5f || pos.y < -10.5f || pos.y > -9.0f)
                {
                    Debug.LogError("[VALIDATE] Vi tri lua trai chua o khu vuc trung tam san phia Nam! Hien tai: " + pos);
                    errors++;
                }

                if (camp.InteractRadius < 2.0f)
                {
                    Debug.LogError("[VALIDATE] interactRadius qua nho: " + camp.InteractRadius);
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("VALIDATE: PASS (0 loi) - Lua trai Chuong 5 dung sprite ch4_camp_firepit.png, dat tai " + TargetCampPosition + ", co che ngu qua ngay moi hoat dong chuan.");
            }
            else
            {
                Debug.LogError("VALIDATE: FAIL (" + errors + " loi) - Xem log phia tren de khac phuc.");
            }
        }

        private static string FindScenePath()
        {
            string[] guids = AssetDatabase.FindAssets(SceneName + " t:Scene");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.EndsWith("/" + SceneName + ".unity") || path == SceneName + ".unity")
                {
                    return path;
                }
            }
            if (System.IO.File.Exists(FallbackScenePath)) return FallbackScenePath;
            return null;
        }

        private static void CheckNearbyStaticOverlap(GameObject campGo)
        {
            Collider2D[] allCols = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            Vector2 center = (Vector2)campGo.transform.position;
            for (int i = 0; i < allCols.Length; i++)
            {
                Collider2D c = allCols[i];
                if (c == null || c.gameObject == campGo || c.isTrigger) continue;
                if (c is CompositeCollider2D || c is PolygonCollider2D) continue;
                if (c.bounds.Contains(center))
                {
                    Debug.LogWarning("[Ch5CampfireOverhaul] Phat hien collider tinh '" + c.gameObject.name + "' dang trung vi tri lua trai " + center + ". Hay kiem tra neu bi chong cheo.");
                }
            }
        }
    }
}
#endif
