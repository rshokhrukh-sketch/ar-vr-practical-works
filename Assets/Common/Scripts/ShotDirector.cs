#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace ARPractice.Common
{
    /// <summary>
    /// Только для редактора: проводит приложение по сценарию в Play Mode (AR — через XR Simulation)
    /// и сохраняет кадры 1080×1920 для презентации. В сборку телефона не попадает.
    /// </summary>
    public class ShotDirector : MonoBehaviour
    {
        public string scenario = "roomify";
        public string outDir = "";
        const int W = 1080, H = 1920;
        RenderTexture _rt;
        int _index;

        void Awake() { DontDestroyOnLoad(gameObject); Application.runInBackground = true; UnityEditor.ShaderUtil.allowAsyncCompilation = false; }   // иначе без фокуса окна Play Mode замирает

        IEnumerator Start()
        {
            Directory.CreateDirectory(outDir);
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            _rt.Create();
            Log("start " + scenario);
            IEnumerator run = scenario == "roomify" ? RunRoomify() : RunTreasure();
            while (true)
            {
                object cur;
                try { if (!run.MoveNext()) break; cur = run.Current; }
                catch (Exception e) { Debug.LogException(e); break; }
                yield return cur;
            }
            Log("done");
            yield return null;
            UnityEditor.EditorApplication.Exit(0);   // delayCall after leaving Play Mode is lost on domain reload
        }

        static void Log(string m) => Debug.Log("[Shots] " + m);

        // ------------------------------------------------------------ кадр
        IEnumerator Shot(string name)
        {
            var cam = Camera.main;
            if (cam == null) { Log("no camera for " + name); yield break; }
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                modes[i] = canvases[i].renderMode;
                if (!canvases[i].isRootCanvas || canvases[i].renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = cam.nearClipPlane + 0.05f + 0.001f * (100 - Mathf.Clamp(canvases[i].sortingOrder, 0, 99));
            }
            var prevTarget = cam.targetTexture;
            cam.targetTexture = _rt;
            yield return null;                 // CanvasScaler пересчитывает масштаб под 1080×1920
            yield return new WaitForEndOfFrame();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = prevTarget;
            for (int i = 0; i < canvases.Length; i++)
                if (canvases[i] != null && modes[i] == RenderMode.ScreenSpaceOverlay) canvases[i].renderMode = RenderMode.ScreenSpaceOverlay;
            _index++;
            string path = Path.Combine(outDir, $"{_index:00}_{name}.png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Log("saved " + path);
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        static bool Click(string name)
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
                if (b.name == name && b.isActiveAndEnabled) { b.onClick.Invoke(); Log("click " + name); return true; }
            Log("button not found: " + name);
            return false;
        }

        IEnumerator LoadScene(string scene)
        {
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
            yield return Wait(0.5f);
        }

        /// <summary>Наклоняем камеру симуляции вниз, чтобы она «увидела» пол/стол (как пользователь с телефоном).</summary>
        static void AimSimCamera(float pitch, float yaw, Vector3 offset)
        {
            var type = Type.GetType("UnityEngine.XR.Simulation.SimulationCameraPoseProvider, Unity.XR.Simulation")
                       ?? FindType("SimulationCameraPoseProvider");
            if (type == null) { Log("sim pose provider type not found"); return; }
            var provider = FindFirstObjectByType(type) as Component;
            if (provider == null) { Log("sim pose provider not found"); return; }
            var t = provider.transform;
            var pose = new Pose(t.position + offset, Quaternion.Euler(pitch, t.eulerAngles.y + yaw, 0));
            var m = type.GetMethod("UpdatePose", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            m?.Invoke(provider, new object[] { pose });
            Log($"sim camera -> {pose.position} {pose.rotation.eulerAngles}");
        }

        // XR Simulation scans the environment only while the camera moves:
        // sweep the simulated camera until a horizontal plane appears, then settle on the target view.
        static IEnumerator ScanSweep(float pitch)
        {
            var type = Type.GetType("UnityEngine.XR.Simulation.SimulationCameraPoseProvider, Unity.XR.Simulation")
                       ?? FindType("SimulationCameraPoseProvider");
            var provider = type != null ? FindFirstObjectByType(type) as Component : null;
            if (provider == null) { Log("sim pose provider not found"); yield return WaitPlanes(25f); yield break; }
            var m = type.GetMethod("UpdatePose", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var p0 = provider.transform.position;
            float yaw0 = provider.transform.eulerAngles.y;
            var right = Quaternion.Euler(0, yaw0, 0) * Vector3.right;
            float t = 0, foundAt = -1;
            while (t < 30f)
            {
                float yaw = yaw0 + 20f * Mathf.Sin(t * 1.3f);
                float pit = pitch + 8f * Mathf.Sin(t * 1.9f);
                var pos = p0 + right * (0.25f * Mathf.Sin(t * 0.9f)) + Vector3.up * (0.05f * Mathf.Sin(t * 1.7f));
                m.Invoke(provider, new object[] { new Pose(pos, Quaternion.Euler(pit, yaw, 0)) });
                var pc = FindFirstObjectByType<ARPlaneController>();
                if (foundAt < 0 && pc != null && pc.HasHorizontalPlane) { foundAt = t; Log("plane found after " + t.ToString("F1") + " s"); }
                if (foundAt >= 0 && t - foundAt > 5f) break;   // let the plane grow
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (foundAt < 0) Log("no plane within sweep");
            // settle smoothly on the final view
            var from = provider.transform.rotation; var fromPos = provider.transform.position;
            var to = Quaternion.Euler(pitch, yaw0, 0);
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.8f)
            {
                m.Invoke(provider, new object[] { new Pose(Vector3.Lerp(fromPos, p0, k), Quaternion.Slerp(from, to, k)) });
                yield return null;
            }
            m.Invoke(provider, new object[] { new Pose(p0, to) });
        }

        static Type FindType(string shortName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                foreach (var t in SafeTypes(asm))
                    if (t.Name == shortName) return t;
            return null;
        }

        static Type[] SafeTypes(Assembly a) { try { return a.GetTypes(); } catch { return Array.Empty<Type>(); } }

        static IEnumerator WaitPlanes(float timeout)
        {
            float t = 0;
            while (t < timeout)
            {
                var pc = FindFirstObjectByType<ARPlaneController>();
                if (pc != null && pc.HasHorizontalPlane) { Log("plane found after " + t.ToString("F1") + " s"); yield break; }
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Log("no plane within " + timeout + " s");
        }

        static Vector2 ScreenAt(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);

        // ------------------------------------------------------------ ПР №1
        IEnumerator RunRoomify()
        {
            yield return Wait(0.7f);
            yield return Shot("splash");
            yield return Wait(2.6f);
            yield return Shot("home");
            Click("CatalogButton");
            yield return Wait(0.9f);
            yield return Shot("catalog");

            global::Roomify.RoomifySession.PendingItemId = "sofa";
            yield return LoadScene("RA_AR");
            yield return Wait(0.8f);
            yield return Shot("ar_scanning");
            yield return ScanSweep(30f);
            yield return Wait(1.2f);
            yield return Shot("ar_plane_ghost");

            var placement = FindFirstObjectByType<global::Roomify.ARPlacementManager>();
            var sofa = placement.TryPlace(ScreenAt(0.5f, 0.6f));
            Log("sofa placed: " + (sofa != null));
            yield return Wait(1.0f);
            yield return Shot("ar_placed");

            placement.SetPendingItem(placement.catalog.Find("floor_lamp"));
            yield return Wait(0.3f);
            placement.TryPlace(ScreenAt(0.13f, 0.62f));
            placement.SetPendingItem(placement.catalog.Find("plant"));
            yield return Wait(0.3f);
            placement.TryPlace(ScreenAt(0.87f, 0.6f));
            placement.SetPendingItem(placement.catalog.Find("coffee_table"));
            yield return Wait(0.3f);
            placement.TryPlace(ScreenAt(0.5f, 0.42f));
            yield return Wait(1.0f);
            yield return Shot("ar_multiple");

            var selector = FindFirstObjectByType<global::Roomify.ARObjectSelector>();
            if (sofa != null) selector.Select(sofa);
            yield return Wait(0.8f);
            yield return Shot("ar_selected");

            var catalog = FindFirstObjectByType<global::Roomify.ARCatalogManager>();
            catalog.Open();
            yield return Wait(0.9f);
            yield return Shot("ar_catalog_sheet");
            catalog.Close();
            yield return Wait(0.6f);
            selector.Select(null);
            yield return Wait(0.4f);

            Click("ShutterButton");
            yield return Wait(1.3f);
            yield return Shot("ar_photo_saved");
        }

        // ------------------------------------------------------------ ПР №2
        IEnumerator RunTreasure()
        {
            yield return Wait(0.6f);
            yield return Shot("splash");
            yield return Wait(3.2f);
            yield return Shot("menu");
            Click("Rules");
            yield return Wait(0.9f);
            yield return Shot("rules");
            Click("Close");
            yield return Wait(0.4f);

            yield return LoadScene("TH_Game");
            yield return Wait(0.8f);
            yield return Shot("ar_scanning");
            yield return ScanSweep(40f);
            yield return Wait(1.2f);
            yield return Shot("ar_plane_found");

            var placement = FindFirstObjectByType<TreasureHunt.ARGamePlacement>();
            placement.TryPlace(ScreenAt(0.5f, 0.45f));
            yield return Wait(1.4f);
            yield return Shot("ar_world_placed");

            var gm = FindFirstObjectByType<TreasureHunt.GameManager>();
            gm.StartGame();
            yield return Wait(4.2f);
            yield return Shot("playing_start");

            var world = placement.World;
            var items = world.itemsParent.GetComponentsInChildren<TreasureHunt.CollectibleItem>();
            for (int i = 0; i < 3 && i < items.Length; i++) { items[i].MarkTargeted(); world.player.Enqueue(items[i]); }
            yield return Wait(1.6f);
            yield return Shot("playing_collect");
            yield return Wait(3.5f);

            gm.Pause();
            yield return Wait(0.8f);
            yield return Shot("pause");
            gm.Resume();
            yield return Wait(0.5f);

            items = world.itemsParent.GetComponentsInChildren<TreasureHunt.CollectibleItem>();
            int n = 0;
            foreach (var it in items)
            {
                if (it.IsCollected) continue;
                var score = FindFirstObjectByType<TreasureHunt.ScoreManager>();
                if (score.GoalReached) break;
                it.Collect();
                n++;
                yield return Wait(0.25f);
            }
            Log("collected extra " + n);
            yield return Wait(1.2f);
            yield return Shot("win_chest");
            yield return Wait(3.0f);
            yield return Shot("win_screen");

            gm.Restart();
            yield return Wait(4.0f);
            var timer = FindFirstObjectByType<TreasureHunt.GameTimer>();
            typeof(TreasureHunt.GameTimer).GetProperty("Remaining").SetValue(timer, 1.2f);
            yield return Wait(2.5f);
            yield return Shot("game_over");
        }
    }
}
#endif
