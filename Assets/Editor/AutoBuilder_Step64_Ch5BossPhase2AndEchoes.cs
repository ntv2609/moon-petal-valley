using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step64_Ch5BossPhase2AndEchoes
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string GloomSlimePrefabPath = "Assets/Prefabs/Enemies/GloomSlime.prefab";
        private const string HollowEchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";
        private const string AddLightMatPath = "Assets/Materials/Lighting/Mat_MoonpetalAdditiveLight.mat";

        [MenuItem("Moonpetal/Step 64/Build Mist Warden Phase 2 & Loneliness Echoes", false, 640)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step64] Khong the chay khi dang Play hoac Compile.");
                return;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step64] Khong tim thay MistPeak_Chapter5.unity. Hay chay Step 63 truoc.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5MistWardenController boss = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (boss == null)
            {
                Debug.LogError("[MV][Step64] Khong tim thay Ch5_MistWarden_Boss. Hay chay Step 63 truoc.");
                return;
            }

            DestroyIfExists("Ch5_LonelinessEchoes");

            Material addMat = AssetDatabase.LoadAssetAtPath<Material>(AddLightMatPath);
            GameObject slimePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GloomSlimePrefabPath);
            GameObject hollowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath);

            GameObject echoesRoot = new GameObject("Ch5_LonelinessEchoes");

            Sprite[] bachIdle = LoadIndexedSprites("Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_", 4);
            Sprite[] maraIdle = LoadIndexedSprites("Assets/Art/Characters/npc_mara/npc_mara_idle_", 4);
            Sprite[] kaelIdle = LoadIndexedSprites("Assets/Art/Characters/npc_kael/npc_kael_idle_", 4);

            Ch5LonelinessEchoNode echoBach = CreateEchoNode(
                echoesRoot.transform,
                "Echo_Loneliness_Bach",
                "echo_bach_porch",
                "Dư Âm: Hiên Vườn Trống (Ông Bach)",
                "Dư Âm Ông Bach",
                "Hiên vườn sau mùa sương... Ông Bach pha hai tách trà rồi đặt một tách xuống chiếc ghế trống, lặng lẽ nhìn ra con đường không người.",
                "Nỗi cô độc của Ông Bach không phải đòn tấn công... Mist Warden chỉ đang nuốt giữ những điều mọi người chẳng dám nói ra.",
                new Vector2(-4.8f, 3.2f),
                bachIdle,
                addMat
            );

            Ch5LonelinessEchoNode echoMara = CreateEchoNode(
                echoesRoot.transform,
                "Echo_Loneliness_Mara",
                "echo_mara_pier",
                "Dư Âm: Bến Thuyền Vắng (Bà Mara)",
                "Dư Âm Bà Mara",
                "Bến thuyền cũ trong sương sớm... Bà Mara vẫn đan thừa một tấm lưới, đặt ngay ngắn bên cột đèn mà không gọi tên ai.",
                "Sương xóa được ký ức, nhưng không xóa được thói quen của trái tim... Mình thấy lớp sương quanh Mist Warden đang run rẩy.",
                new Vector2(4.8f, 3.2f),
                maraIdle,
                addMat
            );

            Ch5LonelinessEchoNode echoKael = CreateEchoNode(
                echoesRoot.transform,
                "Echo_Loneliness_Kael",
                "echo_kael_workshop",
                "Dư Âm: Xưởng Gỗ Một Mình (Ông Kael)",
                "Dư Âm Ông Kael",
                "Trong xưởng gỗ tắt lửa... Ông Kael giữ mãi nửa chiếc đèn bão đã đánh bóng, ngồi nhìn ánh trăng qua khe cửa suốt nhiều năm.",
                "Cả ba mảnh cô độc đều đã được lắng nghe rồi! Mist Warden không còn sức gồng mình nữa đâu!",
                new Vector2(0.0f, -1.6f),
                kaelIdle,
                addMat
            );

            Ch5MistWardenPhase2Controller phase2 = boss.GetComponent<Ch5MistWardenPhase2Controller>();
            if (phase2 == null) phase2 = boss.gameObject.AddComponent<Ch5MistWardenPhase2Controller>();
            phase2.Configure(boss, new[] { echoBach, echoMara, echoKael }, slimePrefab, hollowPrefab);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MV][Step64] HOAN TAT! Da xay dung Pha 2 Vo Giap & 3 Manh Du Am Co Doc.");
            Validate();
        }

        [MenuItem("Moonpetal/Step 64/Validate Step 64 (Ch5 Boss Phase 2 & Echoes)", false, 641)]
        public static void Validate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step64][FAIL] Khong tim thay scene MistPeak_Chapter5.unity.");
                return;
            }

            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            Ch5MistWardenPhase2Controller phase2 = Object.FindAnyObjectByType<Ch5MistWardenPhase2Controller>();
            if (phase2 == null)
            {
                Debug.LogError("[MV][Step64][FAIL] Ch5_MistWarden_Boss thieu Ch5MistWardenPhase2Controller.");
                errors++;
            }

            Ch5LonelinessEchoNode[] echoes = Object.FindObjectsByType<Ch5LonelinessEchoNode>(FindObjectsInactive.Include);
            if (echoes.Length != 3)
            {
                Debug.LogError("[MV][Step64][FAIL] Can dung 3 Ch5LonelinessEchoNode, hien co: " + echoes.Length);
                errors++;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(GloomSlimePrefabPath) == null)
            {
                Debug.LogError("[MV][Step64][FAIL] Thieu prefab " + GloomSlimePrefabPath);
                errors++;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath) == null)
            {
                Debug.LogError("[MV][Step64][FAIL] Thieu prefab " + HollowEchoPrefabPath);
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step64][VALIDATE] PASS (0 errors). San sang choi thu Pha 2 Mist Warden!");
            }
            else
            {
                Debug.LogError("[MV][Step64][VALIDATE] FAIL voi " + errors + " loi.");
            }
        }

        private static Ch5LonelinessEchoNode CreateEchoNode(
            Transform parent,
            string goName,
            string id,
            string title,
            string speaker,
            string memoryLine,
            string lumiLine,
            Vector2 pos,
            Sprite[] frames,
            Material addMat)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (frames != null && frames.Length > 0) sr.sprite = frames[0];
            sr.color = new Color(0.72f, 0.88f, 1.0f, 0.78f);
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 1.4f);

            MoonpetalPointLight2D light2D = go.AddComponent<MoonpetalPointLight2D>();
            light2D.ApplyPreset(PointLightPreset.LumiSpirit, new Vector2(0f, 0.25f), 3.6f, sr, addMat);

            Ch5LonelinessEchoNode node = go.AddComponent<Ch5LonelinessEchoNode>();
            node.Configure(id, title, speaker, memoryLine, lumiLine, frames);
            return node;
        }

        private static Sprite[] LoadIndexedSprites(string prefix, int count)
        {
            var list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(prefix + i.ToString("00") + ".png");
                if (spr != null) list.Add(spr);
            }
            return list.ToArray();
        }

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
