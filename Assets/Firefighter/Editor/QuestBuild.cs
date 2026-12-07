using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Firefighter.Editor
{
    public sealed class QuestBuild : IPreprocessBuildWithReport, IProcessSceneWithReport
    {
        private const string ScenePath = "Assets/Firefighter/Scenes/Training.unity";
        private const string MetaPackage = "com.unity.xr.meta-openxr";
        private const string Loader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        private const string CameraManager = "UnityEngine.XR.ARFoundation.ARCameraManager";
        private const string ArSession = "UnityEngine.XR.ARFoundation.ARSession";
        private const string QuestSupport = "UnityEngine.XR.OpenXR.Features.MetaQuestSupport.MetaQuestFeature";
        private const string OculusTouch = "UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile";
        private const string TouchPlus = "UnityEngine.XR.OpenXR.Features.Interactions.MetaQuestTouchPlusControllerProfile";
        private const string QuestSession = "UnityEngine.XR.OpenXR.Features.Meta.ARSessionFeature";
        private const string Passthrough = "UnityEngine.XR.OpenXR.Features.Meta.ARCameraFeature";
        private const string ManagementKey = "com.unity.xr.management.loader_settings";
        private const int NewInputSystem = 1;
        private const BuildTargetGroup Android = BuildTargetGroup.Android;
        private const string OpenXrMenu = "Project Settings > XR Plug-in Management > OpenXR > Android";
        private static readonly string[] RequiredFeatures =
        {
            QuestSupport, OculusTouch, TouchPlus, QuestSession, Passthrough
        };

        private static AddRequest packageRequest;
        public int callbackOrder => 0;

        [MenuItem("Firefighter/Quest 3/1. Install XR Packages")]
        private static void InstallPackages()
        {
            if (HasPassthroughPackages())
            {
                Debug.Log("Quest XR packages are installed. Run Firefighter > Quest 3 > 2. Configure Android.");
                return;
            }
            if (packageRequest is { IsCompleted: false })
                return;
            packageRequest = Client.Add(MetaPackage);
            EditorApplication.update += CheckInstall;
        }

        private static void CheckInstall()
        {
            if (!packageRequest.IsCompleted)
                return;
            EditorApplication.update -= CheckInstall;
            if (packageRequest.Status == StatusCode.Success)
                Debug.Log("Quest XR packages were installed. After the Editor reloads, run 2. Configure Android.");
            else
                Debug.LogError("Could not install the Quest XR packages. " + packageRequest.Error?.message);
        }

        [MenuItem("Firefighter/Quest 3/2. Configure Android")]
        private static void Configure()
        {
            if (!BuildPipeline.IsBuildTargetSupported(Android, BuildTarget.Android))
            {
                Debug.LogError("Install Android Build Support, Android SDK & NDK Tools, and OpenJDK in Unity Hub for this Editor.");
                return;
            }
            if (!HasPassthroughPackages())
            {
                Debug.LogError("Run 1. Install XR Packages, then wait for Unity to finish importing the packages.");
                return;
            }

            PlayerSettings.productName = "Firefighter";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "kr.hs.cnsa.firefighter");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            EditorUserBuildSettings.buildAppBundle = false;

            var inputHandler = GetSharedInputHandler();
            if (inputHandler != null && inputHandler.intValue != NewInputSystem)
            {
                inputHandler.intValue = NewInputSystem;
                inputHandler.serializedObject.ApplyModifiedProperties();
            }

            // The project opens without the Quest SDK. Access its documented editor APIs only when installed.
            AssignOpenXr();
            EnableFeatures();
            AssetDatabase.SaveAssets();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(Android, BuildTarget.Android);

            var problem = GetSetupProblem();
            if (problem == null)
                Debug.Log("Quest 3 build settings are ready. Use Build in the Meta Quest Build Profiles page, or 3. Build Android APK.");
            else
                Debug.LogWarning(problem);
        }

        private static bool AssignOpenXr()
        {
            Type settingsType = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            Type metadataType = FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            if (settingsType == null || metadataType == null)
                return false;

            EditorBuildSettings.TryGetConfigObject(ManagementKey, out ScriptableObject settings);
            if (settings == null)
            {
                const string folder = "Assets/XR";
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder("Assets", "XR");
                const string assetPath = folder + "/XRGeneralSettings.asset";
                settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance(settingsType);
                    AssetDatabase.CreateAsset(settings, assetPath);
                }
                EditorBuildSettings.AddConfigObject(ManagementKey, settings, true);
            }

            Type[] platformArgument = { typeof(BuildTargetGroup) };
            object[] platform = { Android };
            if (settingsType.GetMethod("HasSettingsForBuildTarget", platformArgument)?.Invoke(settings, platform) is false)
                settingsType.GetMethod("CreateDefaultSettingsForBuildTarget", platformArgument)?.Invoke(settings, platform);
            if (settingsType.GetMethod("HasManagerSettingsForBuildTarget", platformArgument)?.Invoke(settings, platform) is false)
                settingsType.GetMethod("CreateDefaultManagerSettingsForBuildTarget", platformArgument)?.Invoke(settings, platform);

            ScriptableObject general = settingsType.GetMethod("SettingsForBuildTarget", platformArgument)
                ?.Invoke(settings, platform) as ScriptableObject;
            if (general == null)
                return false;
            var initialize = general.GetType().GetProperty("InitManagerOnStart");
            if (initialize?.CanWrite == true)
                initialize.SetValue(general, true);
            var manager = general.GetType().GetProperty("AssignedSettings")?.GetValue(general) as ScriptableObject
                ?? general.GetType().GetProperty("Manager")?.GetValue(general) as ScriptableObject;
            if (manager == null)
                return false;

            var assign = metadataType.GetMethod("AssignLoader", new[] { manager.GetType(), typeof(string), typeof(BuildTargetGroup) });
            assign?.Invoke(null, new object[] { manager, Loader, Android });
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(settings);
            return IsOpenXrAssigned(manager);
        }

        private static bool IsOpenXrAssigned(ScriptableObject manager = null)
        {
            if (manager == null)
            {
                Type type = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
                var general = type?.GetMethod("XRGeneralSettingsForBuildTarget", new[] { typeof(BuildTargetGroup) })
                    ?.Invoke(null, new object[] { Android });
                if (general == null)
                    return false;
                manager = general.GetType().GetProperty("AssignedSettings")?.GetValue(general) as ScriptableObject
                    ?? general.GetType().GetProperty("Manager")?.GetValue(general) as ScriptableObject;
            }
            var loaders = manager?.GetType().GetProperty("activeLoaders")?.GetValue(manager) as System.Collections.IEnumerable;
            return loaders != null && loaders.Cast<object>().Any(active => active?.GetType().FullName == Loader);
        }

        private static ScriptableObject ReadOpenXrSettings()
        {
            Type settingsType = FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            return settingsType?.GetMethod("GetSettingsForBuildTargetGroup", new[] { typeof(BuildTargetGroup) })
                ?.Invoke(null, new object[] { Android }) as ScriptableObject;
        }

        private static ScriptableObject[] ReadFeatures(ScriptableObject settings)
        {
            if (settings == null)
                return Array.Empty<ScriptableObject>();
            var get = settings.GetType().GetMethods().FirstOrDefault(method =>
                method.Name == "GetFeatures" && !method.IsGenericMethod && method.GetParameters().Length == 0);
            return get?.Invoke(settings, null) as ScriptableObject[] ?? Array.Empty<ScriptableObject>();
        }

        private static void EnableFeatures()
        {
            FindType("UnityEditor.XR.OpenXR.Features.FeatureHelpers")
                ?.GetMethod("RefreshFeatures", new[] { typeof(BuildTargetGroup) })
                ?.Invoke(null, new object[] { Android });

            var settings = ReadOpenXrSettings();
            var features = ReadFeatures(settings);
            foreach (var feature in features)
            {
                if (feature == null || !RequiredFeatures.Contains(feature.GetType().FullName))
                    continue;
                feature.GetType().GetProperty("enabled")?.SetValue(feature, true);
                EditorUtility.SetDirty(feature);
            }

            var renderMode = settings?.GetType().GetProperty("renderMode");
            if (renderMode != null && Enum.IsDefined(renderMode.PropertyType, "SinglePassInstanced"))
            {
                renderMode.SetValue(settings, Enum.Parse(renderMode.PropertyType, "SinglePassInstanced"));
                EditorUtility.SetDirty(settings);
            }
        }

        private static bool FeatureEnabled(ScriptableObject[] features, string typeName) =>
            features.Any(feature => feature != null && feature.GetType().FullName == typeName &&
                feature.GetType().GetProperty("enabled")?.GetValue(feature) is true);

        private static bool HasPassthroughPackages() =>
            FindType(CameraManager) != null && FindType(ArSession) != null &&
            FindType(QuestSession) != null && FindType(Passthrough) != null;

        private static SerializedProperty GetSharedInputHandler()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")
                .OfType<PlayerSettings>().FirstOrDefault();
            if (settings == null)
            {
                var loaded = Resources.FindObjectsOfTypeAll<PlayerSettings>();
                if (loaded.Length == 1)
                    settings = loaded[0];
            }

            return settings != null ? new SerializedObject(settings).FindProperty("activeInputHandler") : null;
        }

        private static string GetSetupProblem()
        {
            if (!HasPassthroughPackages())
                return "Unity OpenXR: Meta and AR Foundation are required for passthrough. Run Firefighter > Quest 3 > 1. Install XR Packages and wait for the import.";
            if (!IsOpenXrAssigned())
                return "The Android OpenXR loader is disabled. Run Firefighter > Quest 3 > 2. Configure Android or enable OpenXR in Project Settings > XR Plug-in Management > Android.";

            var features = ReadFeatures(ReadOpenXrSettings());
            if (!FeatureEnabled(features, QuestSupport))
                return "Enable Meta Quest Support in " + OpenXrMenu + ".";
            if (!FeatureEnabled(features, QuestSession))
                return "Enable Meta Quest: Session in " + OpenXrMenu + ".";
            if (!FeatureEnabled(features, Passthrough))
                return "Enable Meta Quest: Camera (Passthrough) in " + OpenXrMenu + ".";
            if (!FeatureEnabled(features, TouchPlus) && !FeatureEnabled(features, OculusTouch))
                return "Enable the Meta Quest Touch Plus or Oculus Touch controller profile in " + OpenXrMenu + ".";
            var inputHandler = GetSharedInputHandler();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool inputSystemOnly = inputHandler == null || inputHandler.intValue == NewInputSystem;
#else
            bool inputSystemOnly = inputHandler?.intValue == NewInputSystem;
#endif
            return inputSystemOnly ? null : "For Quest 3, set Project Settings > Player > Other Settings > Active Input Handling to Input System Package (New), then restart Unity if prompted.";
        }

        [MenuItem("Firefighter/Quest 3/3. Build Android APK")]
        private static void Build()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogError("Run 2. Configure Android and wait for the Android platform switch.");
                return;
            }
            var problem = GetSetupProblem();
            if (problem != null)
            {
                Debug.LogError(problem);
                return;
            }
            const string output = "Builds/Firefighter-Quest3.apk";
            Directory.CreateDirectory("Builds");
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output, BuildTarget.Android, BuildOptions.None);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log("Quest 3 APK is ready at " + Path.GetFullPath(output));
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;
            var problem = GetSetupProblem();
            if (problem != null)
                throw new BuildFailedException(problem);
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.Android || scene.path != ScenePath)
                return;
            Type cameraType = FindType(CameraManager);
            Type sessionType = FindType(ArSession);
            if (cameraType == null || sessionType == null)
                throw new BuildFailedException("The AR Foundation camera and session components are missing. Run 1. Install XR Packages.");
            var camera = scene.GetRootGameObjects().FirstOrDefault(root => root.CompareTag("MainCamera"));
            if (camera == null)
                throw new BuildFailedException("The training scene needs a MainCamera.");
            if (camera.GetComponent(cameraType) == null)
                camera.AddComponent(cameraType);
            if (!scene.GetRootGameObjects().Any(root => root.GetComponent(sessionType) != null))
            {
                var session = new GameObject("Meta Quest AR Session");
                SceneManager.MoveGameObjectToScene(session, scene);
                session.AddComponent(sessionType);
            }
        }

        private static Type FindType(string fullName) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(fullName, false)).FirstOrDefault(type => type != null);
    }
}
