#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARPractice.Common
{
    /// <summary>
    /// Только для редактора: записывает видеодемонстрацию приложения в XR Simulation.
    /// Касания подаются через те же события GestureInput, что и с сенсорного экрана
    /// (обработчики приложения — настоящие), кнопки нажимаются через onClick; точка касания
    /// показывается полупрозрачным кругом. Кадры пишутся в реальном времени (JPG + метка времени),
    /// события сценария — в events.json для титров и звуков при монтаже. В сборку не попадает.
    /// </summary>
    public class VideoDirector : MonoBehaviour
    {
        public string scenario = "roomify";
        public string outDir = "";

        RenderTexture _rt;
        int _frame, _pending;
        float _t0;
        bool _rec;
        readonly StringBuilder _times = new StringBuilder();
        readonly List<string> _events = new List<string>();

        // ------------------------------------------------------------ запуск
        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;   // иначе новые шейдеры в первых кадрах — голубые заглушки
        }

        IEnumerator Start()
        {
            var frames = Path.Combine(outDir, "frames");
            if (Directory.Exists(frames)) Directory.Delete(frames, true);
            Directory.CreateDirectory(frames);
            yield return null;
            Log($"screen {Screen.width}x{Screen.height}");
            _rt = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _rt.Create();
            BuildOverlay();
            _t0 = Time.realtimeSinceStartup;
            _rec = true;
            StartCoroutine(Recorder(frames));
            StartCoroutine(CameraRig());

            IEnumerator run = scenario == "roomify" ? RunRoomify() : RunTreasure();
            while (true)
            {
                object cur;
                try { if (!run.MoveNext()) break; cur = run.Current; }
                catch (Exception e) { Debug.LogException(e); break; }
                yield return cur;
            }
            Mark("end");
            yield return Wait(0.3f);
            _rec = false;
            float wait = 0;
            while (Volatile.Read(ref _pending) > 0 && wait < 30f) { wait += Time.unscaledDeltaTime; yield return null; }
            SaveMeta();
            Log($"done: {_frame} frames, {Time.realtimeSinceStartup - _t0:F1} s");
            yield return null;
            UnityEditor.EditorApplication.Exit(0);
        }

        static void Log(string m) => Debug.Log("[Video] " + m);
        float Now => Time.realtimeSinceStartup - _t0;

        void Mark(string label)
        {
            _events.Add($"  {{\"t\": {Now.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}, \"label\": \"{label}\"}}");
            Log($"{Now:F2} {label}");
            SaveMeta();
        }

        /// <summary>Метки сохраняются сразу — запись переживёт аварийное завершение редактора.</summary>
        void SaveMeta()
        {
            try
            {
                File.WriteAllText(Path.Combine(outDir, "times.txt"), _times.ToString());
                File.WriteAllText(Path.Combine(outDir, "events.json"), "[\n" + string.Join(",\n", _events) + "\n]\n");
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        // ------------------------------------------------------------ запись кадров
        IEnumerator Recorder(string dir)
        {
            int w = _rt.width, h = _rt.height;
            var eof = new WaitForEndOfFrame();
            while (_rec)
            {
                yield return eof;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_rt);
                int idx = _frame++;
                _times.Append(idx).Append(' ').Append(Now.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
                if (idx % 60 == 0) SaveMeta();
                Interlocked.Increment(ref _pending);
                string path = Path.Combine(dir, $"f{idx:000000}.jpg");
                AsyncGPUReadback.Request(_rt, 0, TextureFormat.RGBA32, req =>
                {
                    if (req.hasError) { Interlocked.Decrement(ref _pending); return; }
                    var data = req.GetData<byte>().ToArray();
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try
                        {
                            var jpg = ImageConversion.EncodeArrayToJPG(data, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 90);
                            File.WriteAllBytes(path, jpg);
                        }
                        catch (Exception e) { Debug.LogException(e); }
                        finally { Interlocked.Decrement(ref _pending); }
                    });
                });
            }
        }

        static IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }

        // ------------------------------------------------------------ индикатор касания
        RectTransform _overlay;
        Image _dotA, _dotB;

        void BuildOverlay()
        {
            var go = new GameObject("__TouchOverlay", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 32000;
            _overlay = (RectTransform)go.transform;
            var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Common/UI/circle.png");
            _dotA = MakeDot(sprite);
            _dotB = MakeDot(sprite);
        }

        Image MakeDot(Sprite s)
        {
            var go = new GameObject("Dot", typeof(RectTransform));
            go.transform.SetParent(_overlay, false);
            var img = go.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            img.color = new Color(1, 1, 1, 0);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = Vector2.one * (Screen.width * 0.12f);
            var ring = new GameObject("Ring", typeof(RectTransform)).AddComponent<Image>();
            ring.transform.SetParent(go.transform, false);
            ring.sprite = s; ring.raycastTarget = false;
            ring.color = new Color(0.1f, 0.12f, 0.14f, 0f);
            ring.rectTransform.sizeDelta = rt.sizeDelta * 1.12f;
            ring.transform.SetAsFirstSibling();
            return img;
        }

        void SetDot(Image d, Vector2 pos, float alpha, float scale)
        {
            d.rectTransform.anchoredPosition = pos;
            d.color = new Color(1, 1, 1, 0.55f * alpha);
            d.transform.GetChild(0).GetComponent<Image>().color = new Color(0.1f, 0.12f, 0.14f, 0.22f * alpha);
            d.transform.localScale = Vector3.one * scale;
        }

        IEnumerator TapFx(Vector2 pos)
        {
            for (float t = 0; t < 0.12f; t += Time.unscaledDeltaTime) { SetDot(_dotA, pos, t / 0.12f, Mathf.Lerp(0.6f, 1f, t / 0.12f)); yield return null; }
            SetDot(_dotA, pos, 1f, 1f);
            yield return Wait(0.12f);
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { SetDot(_dotA, pos, 1f - t / 0.3f, 1f + 0.35f * t / 0.3f); yield return null; }
            SetDot(_dotA, pos, 0f, 1f);
        }

        // ------------------------------------------------------------ ввод
        GestureInput Gestures => FindFirstObjectByType<GestureInput>();

        static void Raise(GestureInput g, string evt, params object[] args)
        {
            var f = typeof(GestureInput).GetField(evt, BindingFlags.Instance | BindingFlags.NonPublic);
            var d = f?.GetValue(g) as Delegate;
            d?.DynamicInvoke(args);
        }

        /// <summary>Касание экрана в точке (пиксели экрана): круг + событие Tap, как от пальца.</summary>
        IEnumerator Tap(Vector2 pos, string label = null)
        {
            if (label != null) Mark(label);
            StartCoroutine(TapFx(pos));
            yield return Wait(0.1f);
            var g = Gestures;
            if (g != null) Raise(g, "Tap", pos);
            yield return Wait(0.35f);
        }

        Button FindButton(string name, string under = null)
        {
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.name != name || !b.isActiveAndEnabled) continue;
                if (under != null && !HasAncestor(b.transform, under)) continue;
                return b;
            }
            return null;
        }

        static bool HasAncestor(Transform t, string name)
        {
            for (var p = t.parent; p != null; p = p.parent) if (p.name == name) return true;
            return false;
        }

        static Vector2 ScreenOf(RectTransform rt)
        {
            var c = rt.GetComponentInParent<Canvas>().rootCanvas;
            var cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        /// <summary>Нажатие кнопки интерфейса: круг на кнопке, эффект нажатия, onClick.</summary>
        IEnumerator Press(string name, string under = null, string label = null)
        {
            var b = FindButton(name, under);
            if (b == null) { Log("button not found: " + name); yield break; }
            if (label != null) Mark(label);
            var pos = ScreenOf((RectTransform)b.transform);
            StartCoroutine(TapFx(pos));
            b.transform.localScale = Vector3.one * 0.94f;
            yield return Wait(0.14f);
            b.transform.localScale = Vector3.one;
            b.onClick.Invoke();
            yield return Wait(0.3f);
        }

        /// <summary>Перетаскивание одним пальцем по экрану (DragBegan → Dragged… → DragEnded).</summary>
        IEnumerator Drag(Vector2 from, Vector2 to, float dur, string label = null)
        {
            if (label != null) Mark(label);
            var g = Gestures;
            for (float t = 0; t < 0.12f; t += Time.unscaledDeltaTime) { SetDot(_dotA, from, t / 0.12f, 1f); yield return null; }
            Raise(g, "DragBegan", from);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                var p = Vector2.Lerp(from, to, Smooth(t / dur));
                SetDot(_dotA, p, 1f, 1f);
                Raise(g, "Dragged", p);
                yield return null;
            }
            SetDot(_dotA, to, 1f, 1f);
            Raise(g, "Dragged", to);
            yield return null;
            Raise(g, "DragEnded");
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { SetDot(_dotA, to, 1f - t / 0.25f, 1f); yield return null; }
            SetDot(_dotA, to, 0f, 1f);
        }

        /// <summary>Жест двумя пальцами: масштаб (итоговый множитель) и поворот (градусы).</summary>
        IEnumerator Pinch(Vector2 center, float totalScale, float totalTwist, float dur, string label = null)
        {
            if (label != null) Mark(label);
            var g = Gestures;
            float r0 = Screen.width * 0.14f;
            Raise(g, "PinchBegan");
            float prevS = 1f, prevA = 0f;
            for (float t = 0; t <= dur; t += Time.unscaledDeltaTime)
            {
                float k = Smooth(Mathf.Clamp01(t / dur));
                float s = Mathf.Lerp(1f, totalScale, k), a = totalTwist * k;
                var off = (Vector2)(Quaternion.Euler(0, 0, 35f + a) * Vector3.right) * (r0 * s);
                SetDot(_dotA, center + off, 1f, 0.85f);
                SetDot(_dotB, center - off, 1f, 0.85f);
                Raise(g, "Pinched", s / prevS, a - prevA, center);
                prevS = s; prevA = a;
                yield return null;
            }
            Raise(g, "PinchEnded");
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                SetDot(_dotA, _dotA.rectTransform.anchoredPosition, 1f - t / 0.25f, 0.85f);
                SetDot(_dotB, _dotB.rectTransform.anchoredPosition, 1f - t / 0.25f, 0.85f);
                yield return null;
            }
            SetDot(_dotA, Vector2.zero, 0, 1); SetDot(_dotB, Vector2.zero, 0, 1);
        }

        static float Smooth(float x) => x * x * (3f - 2f * x);

        Vector2 WorldToScreen(Vector3 w)
        {
            var cam = Camera.main;
            var v = cam.WorldToViewportPoint(w);
            return new Vector2(v.x * Screen.width, v.y * Screen.height);
        }

        static Vector2 At(float x, float y) => new Vector2(Screen.width * x, Screen.height * y);

        // ------------------------------------------------------------ «телефон в руке»: камера XR Simulation
        Type _provType;
        MethodInfo _update;
        Vector3 _camPos;
        Quaternion _camRot = Quaternion.identity;
        bool _camActive;
        float _sway = 1f;

        Component Provider()
        {
            _provType ??= Type.GetType("UnityEngine.XR.Simulation.SimulationCameraPoseProvider, Unity.XR.Simulation") ?? FindType("SimulationCameraPoseProvider");
            if (_provType == null) return null;
            _update ??= _provType.GetMethod("UpdatePose", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return FindFirstObjectByType(_provType) as Component;
        }

        void GrabCamera()
        {
            var p = Provider();
            if (p == null) { _camActive = false; return; }
            _camPos = p.transform.position;
            _camRot = p.transform.rotation;
            _camActive = true;
        }

        /// <summary>Лёгкое «дыхание» рук поверх заданной позы камеры — как съёмка с телефона.</summary>
        IEnumerator CameraRig()
        {
            while (true)
            {
                if (_camActive)
                {
                    var p = Provider();
                    if (p != null)
                    {
                        float t = Time.realtimeSinceStartup;
                        var off = new Vector3(Mathf.Sin(t * 0.9f) * 0.006f, Mathf.Sin(t * 1.3f + 1f) * 0.004f, 0) * _sway;
                        var rot = Quaternion.Euler(Mathf.Sin(t * 0.7f + 2f) * 0.35f * _sway, Mathf.Sin(t * 0.5f) * 0.5f * _sway, 0);
                        _update.Invoke(p, new object[] { new Pose(_camPos + _camRot * off, _camRot * rot) });
                    }
                    else _camActive = false;
                }
                yield return null;
            }
        }

        IEnumerator CamTo(Vector3 pos, Vector3 euler, float dur)
        {
            if (!_camActive) GrabCamera();
            if (!_camActive) yield break;
            var p0 = _camPos; var r0 = _camRot; var r1 = Quaternion.Euler(euler);
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = Smooth(t / dur);
                _camPos = Vector3.Lerp(p0, pos, k);
                _camRot = Quaternion.Slerp(r0, r1, k);
                yield return null;
            }
            _camPos = pos; _camRot = r1;
        }

        /// <summary>Облёт вокруг точки на полу (дуга по yaw), камера всё время смотрит на неё.</summary>
        IEnumerator Orbit(Vector3 target, float fromYaw, float toYaw, float radius, float height, float dur)
        {
            if (!_camActive) GrabCamera();
            for (float t = 0; t <= dur; t += Time.unscaledDeltaTime)
            {
                float yaw = Mathf.Lerp(fromYaw, toYaw, Smooth(Mathf.Clamp01(t / dur)));
                var dir = Quaternion.Euler(0, yaw, 0) * Vector3.back;
                _camPos = target + dir * radius + Vector3.up * height;
                _camRot = Quaternion.LookRotation(target - _camPos, Vector3.up);
                yield return null;
            }
        }

        /// <summary>Поиск поверхности: плавные «осматривающие» движения, пока не найдена плоскость (+ запас).</summary>
        IEnumerator Scan(float pitch, float extra)
        {
            GrabCamera();
            if (!_camActive) yield break;
            var p0 = _camPos; float yaw0 = _camRot.eulerAngles.y;
            var right = Quaternion.Euler(0, yaw0, 0) * Vector3.right;
            float t = 0, found = -1;
            float startPitch = 8f;
            while (t < 30f)
            {
                float k = Mathf.Clamp01(t / 1.6f);
                float pit = Mathf.Lerp(startPitch, pitch, Smooth(k)) + 6f * Mathf.Sin(t * 1.6f) * k;
                float yaw = yaw0 + 16f * Mathf.Sin(t * 1.1f);
                _camPos = p0 + right * (0.2f * Mathf.Sin(t * 0.8f));
                _camRot = Quaternion.Euler(pit, yaw, 0);
                var pc = FindFirstObjectByType<ARPlaneController>();
                if (found < 0 && pc != null && pc.HasHorizontalPlane) { found = t; Mark("plane_found"); }
                if (found >= 0 && t - found > extra) break;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return CamTo(p0, new Vector3(pitch, yaw0, 0), 0.9f);
        }

        static Type FindType(string shortName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] ts;
                try { ts = asm.GetTypes(); } catch { continue; }
                foreach (var t in ts) if (t.Name == shortName) return t;
            }
            return null;
        }

        IEnumerator WaitScene(string name)
        {
            float t = 0;
            while (SceneManager.GetActiveScene().name != name && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return Wait(0.4f);
        }

        IEnumerator ScrollTo(ScrollRect sr, float target, float dur)
        {
            if (sr == null) yield break;
            float from = sr.verticalNormalizedPosition;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { sr.verticalNormalizedPosition = Mathf.Lerp(from, target, Smooth(t / dur)); yield return null; }
            sr.verticalNormalizedPosition = target;
        }

        // ------------------------------------------------------------ ПР №1: Roomify AR
        IEnumerator RunRoomify()
        {
            Mark("splash");
            yield return Wait(3.0f);
            Mark("home");
            yield return Wait(2.2f);
            yield return Press("CatalogButton", null, "catalog");
            yield return Wait(1.2f);
            var grid = GameObject.Find("Card_sofa");
            var sr = grid != null ? grid.GetComponentInParent<ScrollRect>() : null;
            yield return ScrollTo(sr, 0.35f, 1.6f);
            yield return Wait(0.6f);
            yield return ScrollTo(sr, 1f, 1.2f);
            yield return Wait(0.5f);
            yield return Press("PlaceButton", "Card_sofa", "pick_sofa");
            yield return WaitScene("RA_AR");

            Mark("ar_start");
            yield return Wait(1.0f);
            Mark("scanning");
            yield return Scan(30f, 3.5f);
            // шаг назад — чтобы в кадр вошла вся будущая расстановка
            var back = _camRot * Vector3.back; back.y = 0; back.Normalize();
            yield return CamTo(_camPos + back * 0.75f + Vector3.up * 0.12f, _camRot.eulerAngles + new Vector3(3f, 0, 0), 1.3f);
            Mark("ghost");
            // предпросмотр «призрака» следует за прицелом — немного ведём камеру
            var basePos = _camPos; var baseEuler = _camRot.eulerAngles;
            yield return CamTo(basePos + new Vector3(0.12f, 0, 0), baseEuler + new Vector3(0, 6f, 0), 1.0f);
            yield return CamTo(basePos, baseEuler, 1.0f);
            yield return Tap(At(0.5f, 0.64f), "place_sofa");
            yield return Wait(1.6f);

            var placement = FindFirstObjectByType<global::Roomify.ARPlacementManager>();
            var selector = FindFirstObjectByType<global::Roomify.ARObjectSelector>();
            global::Roomify.PlacedFurniture Find(string id) { foreach (var p in placement.Placed) if (p != null && p.data.id == id) return p; return null; }
            var sofa0 = Find("sofa");
            Vector3 spot(float side, float fwd) => sofa0 == null ? Vector3.zero : sofa0.transform.position + sofa0.transform.right * side + sofa0.transform.forward * fwd;
            selector.Select(null);
            yield return Wait(0.4f);

            // каталог в AR: журнальный столик перед диваном
            yield return Press("CatalogButton", null, "ar_catalog");
            yield return Wait(1.0f);
            yield return Press("PlaceButton", "Card_coffee_table", "pick_table");
            yield return Wait(0.9f);
            yield return Tap(WorldToScreen(spot(0f, 1.0f)), "place_table");
            yield return Wait(1.0f);
            selector.Select(null);

            // торшер и растение по сторонам дивана
            yield return Press("CatalogButton");
            yield return Wait(0.8f);
            var lampCard = GameObject.Find("Card_floor_lamp");
            if (lampCard != null) yield return ScrollTo(lampCard.GetComponentInParent<ScrollRect>(), 0.55f, 0.8f);
            yield return Press("PlaceButton", "Card_floor_lamp", "pick_lamp");
            yield return Wait(0.7f);
            yield return Tap(WorldToScreen(spot(-1.3f, 0.1f)), "place_lamp");
            yield return Wait(0.6f);
            selector.Select(null);
            yield return Press("CatalogButton");
            yield return Wait(0.8f);
            var plantCard = GameObject.Find("Card_plant");
            if (plantCard != null) yield return ScrollTo(plantCard.GetComponentInParent<ScrollRect>(), 0.0f, 0.9f);
            yield return Press("PlaceButton", "Card_plant", "pick_plant");
            yield return Wait(0.7f);
            yield return Tap(WorldToScreen(spot(1.3f, 0.15f)), "place_plant");
            yield return Wait(1.0f);
            selector.Select(null);
            yield return Wait(0.5f);
            Log("placed: " + placement.Placed.Count);

            // выбор дивана касанием, поворот и масштаб — кнопками и жестом
            var sofa = Find("sofa");
            if (sofa != null) yield return Tap(WorldToScreen(sofa.transform.position + Vector3.up * 0.45f), "select_sofa");
            yield return Wait(1.0f);
            yield return Press("RotateLeft", null, "rotate");
            yield return Wait(0.35f);
            yield return Press("RotateLeft");
            yield return Wait(0.35f);
            yield return Press("RotateRight");
            yield return Wait(0.5f);
            yield return Press("Expand", null, "scale");
            yield return Wait(0.4f);
            yield return Press("Shrink");
            yield return Wait(0.5f);
            if (sofa != null) yield return Pinch(WorldToScreen(sofa.transform.position + Vector3.up * 0.4f), 1.12f, 25f, 1.6f, "pinch");
            yield return Wait(0.4f);
            if (sofa != null) yield return Pinch(WorldToScreen(sofa.transform.position + Vector3.up * 0.4f), 0.9f, -25f, 1.4f);
            yield return Wait(0.6f);

            // перетаскивание столика
            var table = Find("coffee_table");
            if (table != null)
            {
                var from = WorldToScreen(table.transform.position + Vector3.up * 0.3f);
                yield return Drag(from, from + new Vector2(Screen.width * 0.08f, -Screen.height * 0.05f), 1.4f, "drag_table");
            }
            yield return Wait(0.8f);

            // удаление растения и отмена
            var plant = Find("plant");
            if (plant != null) yield return Tap(WorldToScreen(plant.transform.position + Vector3.up * 0.4f), "select_plant");
            yield return Wait(0.8f);
            yield return Press("Delete", null, "delete");
            yield return Wait(1.4f);
            yield return Press("OpenButton", null, "undo");
            yield return Wait(1.2f);
            selector.Select(null);
            yield return Wait(0.6f);

            // осмотр комнаты: обход вокруг расстановки
            Mark("walkaround");
            var center = Vector3.zero; int cnt = 0;
            foreach (var p in placement.Placed) if (p != null) { center += p.transform.position; cnt++; }
            center = cnt > 0 ? center / cnt : _camPos + _camRot * Vector3.forward * 2f;
            var startPos = _camPos; var startEuler = _camRot.eulerAngles;
            var toC = startPos - center; float r = new Vector2(toC.x, toC.z).magnitude; float h = toC.y;
            float yaw0 = Mathf.Atan2(-toC.x, -toC.z) * Mathf.Rad2Deg;
            _sway = 0.6f;
            yield return Orbit(center, yaw0, yaw0 - 28f, r, h, 3.2f);
            yield return Orbit(center, yaw0 - 28f, yaw0 + 22f, r * 0.85f, h * 0.85f, 4.2f);
            yield return CamTo(startPos, startEuler, 1.6f);
            _sway = 1f;
            yield return Wait(0.6f);

            // снимок
            yield return Press("ShutterButton", null, "photo");
            yield return Wait(2.4f);
            Mark("finale");
            yield return Wait(1.5f);
        }

        /// <summary>Отмечает каждый собранный предмет (для звуков при монтаже).</summary>
        IEnumerator WatchScore(TreasureHunt.ScoreManager score)
        {
            int coins = score.Coins, crystals = score.Crystals, stars = score.Stars;
            while (score != null)
            {
                if (score.Coins > coins) Mark("collect_coin");
                if (score.Crystals > crystals) Mark("collect_crystal");
                if (score.Stars > stars) Mark("collect_star");
                coins = score.Coins; crystals = score.Crystals; stars = score.Stars;
                yield return null;
            }
        }

        // ------------------------------------------------------------ ПР №2: AR Treasure Hunt
        IEnumerator RunTreasure()
        {
            Mark("splash");
            yield return Wait(3.4f);
            Mark("menu");
            yield return Wait(2.2f);
            yield return Press("Rules", null, "rules");
            yield return Wait(3.2f);
            yield return Press("Play", "Card", "play");
            yield return WaitScene("TH_Game");

            Mark("ar_start");
            yield return Wait(1.0f);
            Mark("scanning");
            yield return Scan(40f, 3.0f);
            Mark("plane");
            yield return Wait(1.2f);
            yield return Tap(At(0.5f, 0.45f), "place_island");
            yield return Wait(1.8f);

            // подгоняем размер острова жестом и запускаем игру
            yield return Pinch(At(0.5f, 0.45f), 1.15f, 0f, 1.2f, "resize_island");
            yield return Wait(0.6f);
            yield return Press("StartGame", null, "start");
            Mark("countdown");
            yield return Wait(4.6f);
            Mark("playing");

            var placement = FindFirstObjectByType<TreasureHunt.ARGamePlacement>();
            var world = placement.World;
            var score = FindFirstObjectByType<TreasureHunt.ScoreManager>();
            int taps = 0;
            float playStart = Time.realtimeSinceStartup;
            StartCoroutine(WatchScore(score));
            // игрок касается ближайших предметов, робот подъезжает и собирает
            while (!score.GoalReached && Time.realtimeSinceStartup - playStart < 45f)
            {
                var items = world.itemsParent.GetComponentsInChildren<TreasureHunt.CollectibleItem>();
                TreasureHunt.CollectibleItem best = null; float bestD = float.MaxValue;
                foreach (var it in items)
                {
                    if (it.IsCollected || it.IsTargeted) continue;
                    var vp = Camera.main.WorldToViewportPoint(it.transform.position);
                    if (vp.z < 0 || vp.x < 0.08f || vp.x > 0.92f || vp.y < 0.18f || vp.y > 0.82f) continue;
                    float d = Vector3.Distance(it.transform.position, world.player.transform.position);
                    if (d < bestD) { bestD = d; best = it; }
                }
                if (best != null)
                {
                    var hover = best.transform.position + Vector3.up * 0.042f * world.transform.lossyScale.y;
                    yield return Tap(WorldToScreen(hover), taps == 0 ? "tap_item" : null);
                    taps++;
                }
                else yield return Wait(0.3f);
                // ждём, пока робот доедет (не больше 2.6 с), но иногда ставим в очередь второй предмет
                float w = 0;
                while (w < 2.6f && world.player != null && world.player.IsMoving && !(taps % 3 == 1 && w > 0.6f)) { w += Time.unscaledDeltaTime; yield return null; }
                if (taps == 4)
                {
                    yield return Wait(0.4f);
                    yield return Press("PauseButton", null, "pause");
                    yield return Wait(2.2f);
                    yield return Press("Resume", null, "resume");
                    yield return Wait(0.6f);
                }
            }
            Mark("win");
            yield return Wait(6.0f);
            Mark("win_screen");
            yield return Wait(3.0f);

            // второй раунд: показываем окончание по времени
            yield return Press("Again", null, "restart");
            yield return Wait(4.8f);
            var timer = FindFirstObjectByType<TreasureHunt.GameTimer>();
            typeof(TreasureHunt.GameTimer).GetProperty("Remaining").SetValue(timer, 5.5f);
            Mark("time_running_out");
            yield return Wait(6.5f);
            Mark("game_over");
            yield return Wait(3.0f);
            yield return Press("Menu", "GameOverPanel", "to_menu");
            yield return Wait(2.0f);
        }
    }
}
#endif
