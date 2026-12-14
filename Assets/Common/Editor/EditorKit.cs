using System.Collections.Generic;
using System.IO;
using ARPractice.Common;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

namespace ARPractice.EditorTools
{
    /// <summary>Общие помощники генерации ассетов и сцен (используются обоими приложениями).</summary>
    public static class EditorKit
    {
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------ материалы
        public static Material Mat(string folder, string name, Color color, float smoothness = 0.2f, float metallic = 0f,
            Texture2D tex = null, Color? emission = null, float texScale = 1f)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = Shader.Find("Standard");
            m.color = color;
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.mainTexture = tex;
            m.mainTextureScale = Vector2.one * texScale;
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Standard в режиме Fade (полупрозрачность с освещением).</summary>
        public static Material FadeMat(string folder, string name, Color color, float smoothness = 0.5f, Color? emission = null)
        {
            var m = Mat(folder, name, color, smoothness, 0f, null, emission);
            m.SetFloat("_Mode", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material ShaderMat(string folder, string name, string shader, Texture tex, Color? color = null)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            m.mainTexture = tex;
            if (color.HasValue && m.HasProperty("_Color")) m.color = color.Value;
            if (color.HasValue && m.HasProperty("_TintColor")) m.SetColor("_TintColor", color.Value);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------ текстуры / спрайты
        public static Sprite ImportSprite(string path, Vector4 border = default, float ppu = -1, bool mipmaps = false)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) { Debug.LogError("No texture at " + path); return null; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = mipmaps;
            ti.spriteBorder = border;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            if (ppu > 0) ti.spritePixelsPerUnit = ppu;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Texture2D ImportTexture(string path, bool repeat = true, bool alpha = true)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = alpha;
            ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Импорт карты нормалей (тип NormalMap, повтор, мип-уровни).</summary>
        public static Texture2D ImportNormal(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.NormalMap;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Добавить рельеф материалу Standard: карта нормалей и её сила.</summary>
        public static Material WithNormal(Material m, Texture2D normal, float strength = 1f)
        {
            if (m == null || normal == null) return m;
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", strength);
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Font LoadFont(string path) => AssetDatabase.LoadAssetAtPath<Font>(path);

        // ------------------------------------------------------------ меши и префабы
        public static Mesh SaveMesh(Mesh mesh, string folder)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>GameObject с MeshFilter/MeshRenderer из сохранённого меша.</summary>
        public static GameObject MeshObject(string name, Mesh mesh, Material[] mats, Transform parent = null, bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        public static GameObject SavePrefab(GameObject go, string folder)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{go.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Спрайт на сцене, лежащий на полу (для тени, колец, прицела).</summary>
        public static GameObject FlatSprite(string name, Sprite sprite, Color color, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            return go;
        }

        // ------------------------------------------------------------ тема UI
        public static List<Sprite> LoadIcons()
        {
            var list = new List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Common/UI/Icons" }))
                list.Add(AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid)));
            return list;
        }

        /// <summary>Импорт общих UI-спрайтов (9-slice бордюры для скруглённых прямоугольников).</summary>
        public static void ImportCommonUI()
        {
            const string ui = "Assets/Common/UI";
            ImportSprite($"{ui}/rr_40.png", new Vector4(44, 44, 44, 44), 100);
            ImportSprite($"{ui}/rr_24.png", new Vector4(28, 28, 28, 28), 100);
            ImportSprite($"{ui}/rr_12.png", new Vector4(14, 14, 14, 14), 100);
            ImportSprite($"{ui}/circle.png");
            ImportSprite($"{ui}/fade.png");
            ImportSprite($"{ui}/glow.png", default, 128);
            ImportSprite($"{ui}/sparkle.png", default, 128);
            ImportSprite($"{ui}/reticle.png", default, 256);
            ImportSprite($"{ui}/select_ring.png", default, 256);
            ImportSprite($"{ui}/blob_shadow.png", default, 128);
            ImportTexture($"{ui}/plane_dots_light.png");
            ImportTexture($"{ui}/plane_dots_teal.png");
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Common/UI/Icons" }))
                ImportSprite(AssetDatabase.GUIDToAssetPath(guid), default, 100, true);
        }

        public static UITheme CreateTheme(string path)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            var t = AssetDatabase.LoadAssetAtPath<UITheme>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<UITheme>(); AssetDatabase.CreateAsset(t, path); }
            const string ui = "Assets/Common/UI";
            t.rr40 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/rr_40.png");
            t.rr24 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/rr_24.png");
            t.rr12 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/rr_12.png");
            t.circle = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/circle.png");
            t.fade = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/fade.png");
            t.glow = AssetDatabase.LoadAssetAtPath<Sprite>($"{ui}/glow.png");
            t.icons = LoadIcons();
            EditorUtility.SetDirty(t);
            return t;
        }

        // ------------------------------------------------------------ UI-каркас сцены
        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = sortingOrder;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080, 1920);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.35f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static void CreateEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static ScreenFader CreateFader(Color color)
        {
            var c = CreateCanvas("FaderCanvas", 100);
            var img = UIKit.Image(c.transform, "Fader", null, color, true);
            UIKit.Stretch(img.rectTransform);
            img.gameObject.AddComponent<CanvasGroup>();
            return img.gameObject.AddComponent<ScreenFader>();
        }

        public static Light CreateSun(Vector3 euler, float intensity, bool shadows, Color color)
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.55f;
            return l;
        }

        public static void Ambient(Color sky, Color equator, Color ground)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        }

        // ------------------------------------------------------------ AR-каркас
        public struct ARRig
        {
            public ARSession session;
            public XROrigin origin;
            public Camera camera;
            public ARPlaneManager planes;
            public ARRaycastManager raycasts;
            public ARAnchorManager anchors;
        }

        /// <summary>
        /// AR Session + XR Origin (Mobile AR) с AR Camera (ARCameraManager, ARCameraBackground,
        /// TrackedPoseDriver) и менеджерами плоскостей, raycast и якорей.
        /// </summary>
        public static ARRig CreateARRig(GameObject planePrefab)
        {
            var rig = new ARRig();
            var sessionGO = new GameObject("AR Session");
            rig.session = sessionGO.AddComponent<ARSession>();
            sessionGO.AddComponent<ARInputManager>();

            var originGO = new GameObject("XR Origin (Mobile AR)");
            var origin = originGO.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGO.transform, false);
            var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
            camGO.transform.SetParent(offset.transform, false);
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGO.AddComponent<AudioListener>();
            camGO.AddComponent<ARCameraManager>();
            camGO.AddComponent<ARCameraBackground>();

            // Поза камеры берётся из трекинга устройства через Input System
            var tpd = camGO.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            var pos = new InputAction("Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            pos.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rot = new InputAction("Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rot.AddBinding("<HandheldARInputDevice>/deviceRotation");
            var state = new InputAction("Tracking State", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer");
            state.AddBinding("<HandheldARInputDevice>/trackingState");
            tpd.positionInput = new InputActionProperty(pos);
            tpd.rotationInput = new InputActionProperty(rot);
            tpd.trackingStateInput = new InputActionProperty(state);

            origin.Camera = cam;
            origin.CameraFloorOffsetObject = offset;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;
            origin.CameraYOffset = 0f;

            rig.planes = originGO.AddComponent<ARPlaneManager>();
            rig.planes.planePrefab = planePrefab;
            rig.planes.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
            rig.raycasts = originGO.AddComponent<ARRaycastManager>();
            rig.anchors = originGO.AddComponent<ARAnchorManager>();
            rig.origin = origin;
            rig.camera = cam;
            return rig;
        }

        /// <summary>Префаб визуализации плоскости: точки + тонкий контур.</summary>
        public static GameObject CreatePlanePrefab(string folder, string name, Texture2D dots, Color lineColor, float dotsPerMeter)
        {
            var go = new GameObject(name);
            go.AddComponent<ARPlane>();
            go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var mat = ShaderMat(folder, name + "_Fill", "Unlit/Transparent", dots);
            mat.mainTextureScale = Vector2.one * dotsPerMeter;
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = ShaderMat(folder, name + "_Line", "Sprites/Default", null, lineColor);
            lr.startColor = lr.endColor = lineColor;
            lr.widthMultiplier = 0.004f;
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.numCornerVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<ARPlaneMeshVisualizer>();
            return SavePrefab(go, folder);
        }

        /// <summary>Рендер префаба в PNG с прозрачным фоном (миниатюры каталога и материалы для презентации).</summary>
        public static void RenderThumbnail(GameObject prefab, string pngPath, int size, Vector3 viewDir, Color? bg = null, float fov = 22f, float padding = 1.12f)
        {
            var root = new GameObject("__thumb");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(root.transform, false);
            root.transform.position = new Vector3(1000, 1000, 1000);

            var b = new Bounds(inst.transform.position, Vector3.zero);
            bool first = true;
            // Renderer.bounds у свежего экземпляра в редакторе бывает пустым — считаем по мешам
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = m.MultiplyPoint3x4(corner);
                    if (first) { b = new Bounds(w, Vector3.zero); first = false; } else b.Encapsulate(w);
                }
            }

            var camGO = new GameObject("__cam");
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg ?? new Color(0, 0, 0, 0);
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f;
            cam.allowHDR = false;
            float radius = b.extents.magnitude * padding;
            float dist = radius / Mathf.Sin(fov * 0.5f * Mathf.Deg2Rad);
            cam.transform.position = b.center + viewDir.normalized * dist;
            cam.transform.LookAt(b.center);

            var lightGO = new GameObject("__light");
            var l = lightGO.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f; l.shadows = LightShadows.None;
            lightGO.transform.rotation = Quaternion.LookRotation(-viewDir.normalized + Vector3.down * 0.9f + Vector3.left * 0.4f);
            var fillGO = new GameObject("__fill");
            var f = fillGO.AddComponent<Light>();
            f.type = LightType.Directional; f.intensity = 0.35f; f.shadows = LightShadows.None;
            fillGO.transform.rotation = Quaternion.LookRotation(new Vector3(0.6f, -0.2f, 0.5f));

            // Без MSAA (ReadPixels из MSAA-текстуры в batchmode/D3D12 даёт пустой кадр):
            // рендер в 2× разрешении и усреднение 2×2 для сглаживания краёв.
            int big = size * 2;
            var rt = new RenderTexture(big, big, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            rt.Create();
            cam.enabled = false;
            cam.targetTexture = rt;
            // в batchmode шейдеры компилируются асинхронно — объекты пропускаются в первом кадре
            bool asyncPrev = EditorSettings.asyncShaderCompilation;
            EditorSettings.asyncShaderCompilation = false;
            ShaderUtil.allowAsyncCompilation = false;
            cam.Render();
            cam.Render();
            ShaderUtil.allowAsyncCompilation = true;
            EditorSettings.asyncShaderCompilation = asyncPrev;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var src = new Texture2D(big, big, TextureFormat.RGBA32, false);
            src.ReadPixels(new Rect(0, 0, big, big), 0, 0);
            src.Apply();
            RenderTexture.active = prev;

            var px = src.GetPixels32();
            var outPx = new Color32[size * size];
            int visible = 0;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int r = 0, g = 0, bl = 0, a = 0;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++)
                        {
                            var c = px[(y * 2 + dy) * big + x * 2 + dx];
                            r += c.r * c.a; g += c.g * c.a; bl += c.b * c.a; a += c.a;
                        }
                    // усреднение с учётом альфы, чтобы края не темнели
                    outPx[y * size + x] = a > 0
                        ? new Color32((byte)(r / a), (byte)(g / a), (byte)(bl / a), (byte)(a / 4))
                        : new Color32(0, 0, 0, 0);
                    if (a > 0) visible++;
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(outPx);
            tex.Apply();
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            if (visible < size * size / 100) Debug.LogWarning($"[Thumb] {pngPath}: почти пустой кадр ({visible} px)");
            else Debug.Log($"[Thumb] {pngPath}: {visible} px");
            var mid = px[big * big / 2 + big / 2];
            Debug.Log($"[Thumb] center pixel {mid}, cam {cam.transform.position} -> {b.center}, r={radius:F2}, renderers={inst.GetComponentsInChildren<Renderer>().Length}");
            Object.DestroyImmediate(src);

            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGO);
            Object.DestroyImmediate(lightGO);
            Object.DestroyImmediate(fillGO);
            Object.DestroyImmediate(root);
        }

        public static void AddCollider(GameObject go, bool box = true)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            var bc = go.AddComponent<BoxCollider>();
            bc.center = go.transform.InverseTransformPoint(b.center);
            bc.size = b.size;
        }
    }
}
