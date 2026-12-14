using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace ARPractice.EditorTools
{
    /// <summary>
    /// Настройка проекта под Android + ARCore и сборка APK.
    /// Запуск из командной строки:
    ///   Unity -batchmode -projectPath . -executeMethod ARPractice.EditorTools.ProjectSetup.Configure -quit
    ///   Unity -batchmode -projectPath . -buildTarget Android -executeMethod ARPractice.EditorTools.ProjectSetup.BuildAll -quit
    /// </summary>
    public static class ProjectSetup
    {
        public const string BuildsDir = "../Builds";

        [MenuItem("AR Practice/1. Настроить проект (Android + ARCore)")]
        public static void Configure()
        {
            // --- Player
            PlayerSettings.companyName = "AR Practice";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Minimal);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            // ARCore работает с OpenGL ES 3; Vulkan отключаем для совместимости
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.MTRendering = true;

            // --- Только новая система ввода (Input System)
            SetActiveInputHandler(1);

            // --- XR Plug-in Management: ARCore для Android, XR Simulation для редактора
            ConfigureXR();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Project configured for Android + ARCore");
        }

        static void SetActiveInputHandler(int value)
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue != value)
            {
                prop.intValue = value;
                so.ApplyModifiedProperties();
                Debug.Log("[Setup] activeInputHandler = " + value + " (нужен перезапуск редактора)");
            }
        }

        static void ConfigureXR()
        {
            EditorKit.EnsureFolder("Assets/XR");
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            Assign(perTarget, BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader");
            Assign(perTarget, BuildTargetGroup.Standalone, "UnityEngine.XR.Simulation.SimulationLoader");

            // ARCore «необязателен»: приложение устанавливается на любое устройство,
            // а поддержку AR проверяет ARSession.CheckAvailability() во время работы
            var arcore = ARCoreSettings.GetOrCreateSettings();
            arcore.requirement = ARCoreSettings.Requirement.Optional;
            arcore.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arcore);
            ARCoreSettings.currentSettings = arcore;
        }

        static void Assign(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group, string loader)
        {
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var settings = perTarget.SettingsForBuildTarget(group);
            settings.InitManagerOnStart = true;
            bool ok = XRPackageMetadataStore.AssignLoader(settings.AssignedSettings, loader, group);
            Debug.Log($"[Setup] XR loader {loader} for {group}: {ok}");
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(settings.AssignedSettings);
        }

        // ================================================================ сборка
        public static bool BuildApp(string productName, string appId, string[] scenes, string iconPath, string apkName)
        {
            PlayerSettings.productName = productName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, appId);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(BuildsDir);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(BuildsDir, apkName),
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Build] {apkName}: {s.result}, {s.totalSize / (1024f * 1024f):0.0} MB, errors {s.totalErrors}, time {s.totalTime}");
            return s.result == BuildResult.Succeeded;
        }

        public static void BuildAll()
        {
            bool a = Roomify.EditorTools.RoomifyBuilder.BuildAPK();
            bool b = TreasureHunt.EditorTools.TreasureBuilder.BuildAPK();
            if (Application.isBatchMode) EditorApplication.Exit(a && b ? 0 : 1);
        }

        /// <summary>Перегенерация Roomify AR (модели, миниатюры) и сборка обоих APK.</summary>
        public static void RebuildRoomify()
        {
            bool ok;
            try
            {
                EditorKit.ImportCommonUI();
                Roomify.EditorTools.RoomifyBuilder.Generate();
                AssetDatabase.SaveAssets();
                ok = Roomify.EditorTools.RoomifyBuilder.BuildAPK();
                ok &= TreasureHunt.EditorTools.TreasureBuilder.BuildAPK();
            }
            catch (Exception e) { Debug.LogException(e); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Полный цикл из командной строки: генерация обоих приложений.</summary>
        public static void GenerateAll()
        {
            try
            {
                EditorKit.ImportCommonUI();
                Roomify.EditorTools.RoomifyBuilder.Generate();
                TreasureHunt.EditorTools.TreasureBuilder.Generate();
                var scenes = Roomify.EditorTools.RoomifyBuilder.Scenes.Concat(TreasureHunt.EditorTools.TreasureBuilder.Scenes)
                    .Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
                EditorBuildSettings.scenes = scenes;
                AssetDatabase.SaveAssets();
                Debug.Log("[Generate] done");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
