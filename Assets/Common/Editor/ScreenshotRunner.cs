using System;
using System.IO;
using System.Reflection;
using ARPractice.Common;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ARPractice.EditorTools
{
    /// <summary>
    /// Скриншоты для презентаций: открывает стартовую сцену приложения, добавляет ShotDirector
    /// и запускает Play Mode (AR-сцены работают через XR Simulation).
    /// Запуск: Unity.exe -projectPath … -executeMethod ARPractice.EditorTools.ScreenshotRunner.Roomify
    /// (без -batchmode: нужен графический редактор).
    /// </summary>
    public static class ScreenshotRunner
    {
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        [MenuItem("AR Practice/6. Скриншоты Roomify AR (XR Simulation)")]
        public static void Roomify() => Run("roomify", global::Roomify.EditorTools.RoomifyBuilder.MenuScene, "PR1_ROOMIFY_AR");

        [MenuItem("AR Practice/7. Скриншоты AR Treasure Hunt (XR Simulation)")]
        public static void Treasure() => Run("treasure", global::TreasureHunt.EditorTools.TreasureBuilder.MenuScene, "PR2_AR_TREASURE_HUNT");

        // ---------------- видеодемонстрация (кадры + события для монтажа)
        [MenuItem("AR Practice/10. Видео Roomify AR (XR Simulation)")]
        public static void VideoRoomify() => RunVideo("roomify", global::Roomify.EditorTools.RoomifyBuilder.MenuScene, "PR1_ROOMIFY_AR");

        [MenuItem("AR Practice/11. Видео AR Treasure Hunt (XR Simulation)")]
        public static void VideoTreasure() => RunVideo("treasure", global::TreasureHunt.EditorTools.TreasureBuilder.MenuScene, "PR2_AR_TREASURE_HUNT");

        static void RunVideo(string scenario, string scene, string folder)
        {
            SimEnvironmentBuilder.EnsureAndAssign();
            SetGameViewSize(720, 1280);
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var go = new GameObject("__VideoDirector");
            var d = go.AddComponent<VideoDirector>();
            d.scenario = scenario;
            d.outDir = Path.Combine(Root, "Video", folder);
            EditorApplication.isPlaying = true;
        }

        /// <summary>Фиксированное разрешение окна Game (портрет телефона) — через внутренний API редактора.</summary>
        static void SetGameViewSize(int w, int h)
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var inst = single.GetProperty("instance").GetValue(null);
                var cg = sizesType.GetProperty("currentGroupType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
                int groupType = Convert.ToInt32(cg.GetValue(cg.GetGetMethod(true).IsStatic ? null : inst));
                var group = sizesType.GetMethod("GetGroup").Invoke(inst, new object[] { groupType });
                var gType = group.GetType();
                int total = (int)gType.GetMethod("GetTotalCount").Invoke(group, null);
                int index = -1;
                for (int i = 0; i < total; i++)
                {
                    var sz = gType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                    var st = sz.GetType();
                    if ((int)st.GetProperty("width").GetValue(sz) == w && (int)st.GetProperty("height").GetValue(sz) == h &&
                        st.GetProperty("sizeType").GetValue(sz).ToString() == "FixedResolution") { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                    var ctor = sizeType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) });
                    var nsz = ctor.Invoke(new object[] { Enum.Parse(enumType, "FixedResolution"), w, h, $"Video {w}x{h}" });
                    gType.GetMethod("AddCustomSize").Invoke(group, new[] { nsz });
                    index = total;
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var gv = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null) prop.SetValue(gv, index);
                else gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(gv, new object[] { index, null });
                Debug.Log($"[Video] game view size -> {w}x{h} (index {index})");
            }
            catch (Exception e) { Debug.LogWarning("[Video] не удалось задать размер Game View: " + e); }
        }

        static void Run(string scenario, string scene, string folder)
        {
            SimEnvironmentBuilder.EnsureAndAssign();
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
            var go = new GameObject("__ShotDirector");
            var d = go.AddComponent<ShotDirector>();
            d.scenario = scenario;
            d.outDir = Path.Combine(Root, "Screenshots", folder, "raw");
            EditorApplication.isPlaying = true;
        }
    }
}
