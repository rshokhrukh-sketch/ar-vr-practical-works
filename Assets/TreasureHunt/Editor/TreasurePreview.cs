using System.IO;
using ARPractice.EditorTools;
using UnityEditor;
using UnityEngine;

namespace TreasureHunt.EditorTools
{
    /// <summary>
    /// Рендер 3D-объектов игры на прозрачном фоне (для отчёта и проверки моделей):
    /// остров целиком, робот, сундук, ящик и три типа сокровищ.
    /// Результат: Screenshots/PR2_AR_TREASURE_HUNT/models/*.png
    /// </summary>
    public static class TreasurePreview
    {
        const string Tmp = "Assets/__preview";

        [MenuItem("AR Practice/9. Рендер моделей AR Treasure Hunt")]
        public static void RenderAll()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Screenshots/PR2_AR_TREASURE_HUNT/models"));
            Directory.CreateDirectory(outDir);
            var view = new Vector3(0.55f, 0.62f, 1f);
            Render("Assets/TreasureHunt/Prefabs/TH_World.prefab", null, outDir + "/island.png", view, 1024);
            Render("Assets/TreasureHunt/Prefabs/TH_Coin.prefab", null, outDir + "/coin.png", new Vector3(0.35f, 0.25f, 1f), 512);
            Render("Assets/TreasureHunt/Prefabs/TH_Crystal.prefab", null, outDir + "/crystal.png", new Vector3(0.4f, 0.35f, 1f), 512);
            Render("Assets/TreasureHunt/Prefabs/TH_Star.prefab", null, outDir + "/star.png", new Vector3(0.3f, 0.2f, 1f), 512);
            Render("Assets/TreasureHunt/Prefabs/TH_World.prefab", "TH_Robot", outDir + "/robot.png", new Vector3(0.6f, 0.35f, 1f), 512);
            Render("Assets/TreasureHunt/Prefabs/TH_World.prefab", "TH_Chest", outDir + "/chest.png", new Vector3(0.6f, 0.55f, 1f), 512);
            if (AssetDatabase.IsValidFolder(Tmp)) AssetDatabase.DeleteAsset(Tmp);
            Debug.Log("[Preview] done → " + outDir);
        }

        static void Render(string prefabPath, string child, string png, Vector3 view, int size)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogWarning("[Preview] нет префаба " + prefabPath); return; }
            if (child != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Transform found = null;
                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith(child)) { found = t; break; }
                if (found == null) { Object.DestroyImmediate(inst); Debug.LogWarning("[Preview] нет объекта " + child); return; }
                var copy = Object.Instantiate(found.gameObject);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = found.lossyScale;
                copy.SetActive(true);
                foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                EditorKit.EnsureFolder(Tmp);
                string tmpPath = $"{Tmp}/{child}.prefab";
                prefab = PrefabUtility.SaveAsPrefabAsset(copy, tmpPath);
                Object.DestroyImmediate(copy);
                Object.DestroyImmediate(inst);
            }
            string assetPng = $"{Tmp}/{Path.GetFileName(png)}";
            EditorKit.EnsureFolder(Tmp);
            EditorKit.RenderThumbnail(prefab, assetPng, size, view, null, 22f, 1.02f);
            File.Copy(Path.GetFullPath(assetPng), png, true);
        }
    }
}
