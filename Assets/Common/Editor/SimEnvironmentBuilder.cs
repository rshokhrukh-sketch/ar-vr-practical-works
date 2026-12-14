using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ARPractice.EditorTools
{
    /// <summary>
    /// Окружение для Unity XR Simulation: светлая комната (деревянный пол, стены, окно, ковёр, свет).
    /// Используется только в редакторе для проверки AR-логики без телефона и для скриншотов отчёта;
    /// в APK не попадает. Стандартное окружение пакета — маленькая серая коробка без света.
    /// </summary>
    public static class SimEnvironmentBuilder
    {
        const string Folder = "Assets/Common/Simulation";
        const string PrefabPath = Folder + "/SIM_Apartment.prefab";
        const string PrefsPath = "Assets/XR/UserSimulationSettings/Resources/XRSimulationPreferences.asset";

        [MenuItem("AR Practice/8. Окружение XR Simulation (комната)")]
        public static void EnsureAndAssign()
        {
            var prefab = Build();
            var prefs = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PrefsPath);
            if (prefs == null) { Debug.LogWarning("[SimEnv] XRSimulationPreferences не найден"); return; }
            var so = new SerializedObject(prefs);
            so.FindProperty("m_EnvironmentPrefab").objectReferenceValue = prefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(prefs);
            AssetDatabase.SaveAssets();
            Debug.Log("[SimEnv] окружение назначено: " + PrefabPath);
        }

        static GameObject Build()
        {
            EditorKit.EnsureFolder(Folder);
            var wood = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/Textures/tex_wood.png");
            var fabric = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Common/Textures/tex_fabric.png");
            string mf = Folder + "/Materials";
            var mFloor = EditorKit.Mat(mf, "SIM_Floor", Hex("D9BE97"), 0.35f, 0, wood, null, 6f);
            var mWall = EditorKit.Mat(mf, "SIM_Wall", Hex("F1ECE4"), 0.05f);
            var mWallAccent = EditorKit.Mat(mf, "SIM_WallAccent", Hex("DCD3C5"), 0.05f);
            var mSkirt = EditorKit.Mat(mf, "SIM_Skirting", Hex("FAF8F4"), 0.2f);
            var mRug = EditorKit.Mat(mf, "SIM_Rug", Hex("E4D8C6"), 0.02f, 0, fabric, null, 4f);
            var mWindow = EditorKit.Mat(mf, "SIM_Window", Hex("DDEBF3"), 0.6f, 0, null, Hex("CFE3EE") * 0.9f);
            var mFrame = EditorKit.Mat(mf, "SIM_Frame", Hex("FFFFFF"), 0.3f);
            var mArt = EditorKit.Mat(mf, "SIM_Art", Hex("9DB29C"), 0.1f);
            var mArt2 = EditorKit.Mat(mf, "SIM_Art2", Hex("C9885F"), 0.1f);

            var root = new GameObject("SIM_Apartment");
            Box(root, "Floor", new Vector3(0, -0.05f, 0.5f), new Vector3(8, 0.1f, 9), mFloor, true);
            Box(root, "WallBack", new Vector3(0, 1.4f, 1.55f), new Vector3(8, 2.8f, 0.1f), mWall, true);
            Box(root, "WallLeft", new Vector3(-3.05f, 1.4f, 0.5f), new Vector3(0.1f, 2.8f, 9), mWallAccent, true);
            Box(root, "WallRight", new Vector3(3.55f, 1.4f, 0.5f), new Vector3(0.1f, 2.8f, 9), mWall, true);
            Box(root, "SkirtBack", new Vector3(0, 0.04f, 1.49f), new Vector3(8, 0.08f, 0.02f), mSkirt, false);
            Box(root, "SkirtLeft", new Vector3(-2.99f, 0.04f, 0.5f), new Vector3(0.02f, 0.08f, 9), mSkirt, false);
            Box(root, "SkirtRight", new Vector3(3.49f, 0.04f, 0.5f), new Vector3(0.02f, 0.08f, 9), mSkirt, false);
            Box(root, "Rug", new Vector3(0, 0.004f, 0.1f), new Vector3(2.9f, 0.008f, 2.0f), mRug, false);
            // окно на задней стене
            Box(root, "WindowFrame", new Vector3(1.7f, 1.45f, 1.485f), new Vector3(1.6f, 1.7f, 0.04f), mFrame, false);
            Box(root, "WindowGlassL", new Vector3(1.32f, 1.45f, 1.46f), new Vector3(0.7f, 1.55f, 0.02f), mWindow, false);
            Box(root, "WindowGlassR", new Vector3(2.08f, 1.45f, 1.46f), new Vector3(0.7f, 1.55f, 0.02f), mWindow, false);
            // картины
            Box(root, "ArtFrame", new Vector3(-1.1f, 1.55f, 1.49f), new Vector3(0.95f, 0.68f, 0.03f), mFrame, false);
            Box(root, "Art", new Vector3(-1.1f, 1.55f, 1.47f), new Vector3(0.85f, 0.58f, 0.02f), mArt, false);
            Box(root, "ArtFrame2", new Vector3(-0.35f, 1.4f, 1.49f), new Vector3(0.42f, 0.55f, 0.03f), mFrame, false);
            Box(root, "Art2", new Vector3(-0.35f, 1.4f, 1.47f), new Vector3(0.34f, 0.47f, 0.02f), mArt2, false);

            var sun = new GameObject("WindowLight").AddComponent<Light>();
            sun.transform.SetParent(root.transform, false);
            sun.type = LightType.Directional;
            sun.color = Hex("FFF0DC");
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.6f;
            sun.transform.rotation = Quaternion.Euler(48f, 205f, 0f);
            var fill = new GameObject("FillLight").AddComponent<Light>();
            fill.transform.SetParent(root.transform, false);
            fill.type = LightType.Directional;
            fill.color = Hex("E8EEF5");
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(30f, 20f, 0f);

            var envType = FindType("UnityEngine.XR.Simulation.SimulationEnvironment");
            if (envType == null) throw new Exception("SimulationEnvironment type not found");
            var env = root.AddComponent(envType);
            var so = new SerializedObject(env);
            var start = so.FindProperty("m_CameraStartingPose");
            start.FindPropertyRelative("position").vector3Value = new Vector3(0f, 1.5f, -2.6f);
            start.FindPropertyRelative("rotation").quaternionValue = Quaternion.Euler(28f, 0f, 0f);
            so.FindProperty("m_CameraMovementBounds").boundsValue = new Bounds(new Vector3(0.25f, 1.3f, 0.5f), new Vector3(6.4f, 2.4f, 8.8f));
            so.FindProperty("m_DefaultViewPivot").vector3Value = new Vector3(0, 0.5f, 0.5f);
            so.FindProperty("m_DefaultViewSize").floatValue = 5f;
            var rs = so.FindProperty("m_RenderSettings");
            if (rs != null)
            {
                rs.FindPropertyRelative("m_AmbientMode").intValue = (int)AmbientMode.Trilight;
                rs.FindPropertyRelative("m_AmbientSkyColor").colorValue = Hex("C9CED6");
                rs.FindPropertyRelative("m_AmbientEquatorColor").colorValue = Hex("B9B0A4");
                rs.FindPropertyRelative("m_AmbientGroundColor").colorValue = Hex("7A6A58");
                rs.FindPropertyRelative("m_AmbientIntensity").floatValue = 1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        static void Box(GameObject parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static Type FindType(string fullName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }
    }
}
