using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using Game.Managers;
using Game.CameraSystem;
using Game.World;
using Game.Audio;
using Game.Optimization;
using Game.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// Editor tool to quickly set up the game scene with all required systems.
    /// </summary>
    public static class SceneInitializer
    {
        [MenuItem("Game Dreaming Fields/Initialize New Scene", false, 0)]
        public static void InitializeScene()
        {
            if (!EditorUtility.DisplayDialog("Initialize Scene",
                "This will create all required game systems in the current scene. Continue?",
                "Yes, Set Up Scene", "Cancel"))
                return;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();

            // Create root GameObjects
            GameObject systemsRoot = CreateSystemObject("_GameSystems");
            GameObject worldRoot = CreateSystemObject("_World");
            GameObject uiRoot = CreateSystemObject("_UI");

            // 1. GameManager
            GameObject gmObj = CreateSystemObject("GameManager");
            gmObj.transform.SetParent(systemsRoot.transform);
            GameManager gm = Undo.AddComponent<GameManager>(gmObj);

            // 2. Day/Night Cycle
            GameObject dnObj = CreateSystemObject("DayNightCycle");
            dnObj.transform.SetParent(systemsRoot.transform);
            DayNightCycle dnc = Undo.AddComponent<DayNightCycle>(dnObj);

            // Sun light
            GameObject sunObj = CreateSystemObject("Sun");
            sunObj.transform.SetParent(dnObj.transform);
            Light sunLight = Undo.AddComponent<Light>(sunObj);
            sunLight.type = LightType.Directional;
            sunLight.intensity = 1f;
            sunLight.shadowStrength = 0.6f;
            sunLight.shadowBias = 0.01f;
            sunLight.shadowNormalBias = 0.4f;
            SerializedObject sunSo = new SerializedObject(sunLight);
            sunSo.FindProperty("m_Shadows.m_Type").intValue = 2; // Soft shadows
            sunSo.ApplyModifiedProperties();
            var dncSo = new SerializedObject(dnc);
            dncSo.FindProperty("sunLight").objectReferenceValue = sunLight;
            dncSo.FindProperty("sunTransform").objectReferenceValue = sunObj.transform;
            dncSo.ApplyModifiedProperties();

            // Moon light
            GameObject moonObj = CreateSystemObject("Moon");
            moonObj.transform.SetParent(dnObj.transform);
            Light moonLight = Undo.AddComponent<Light>(moonObj);
            moonLight.type = LightType.Directional;
            moonLight.intensity = 0.15f;
            moonLight.color = new Color(0.4f, 0.5f, 0.8f);
            moonLight.shadows = LightShadows.None;
            SerializedObject moonSo = new SerializedObject(dnc);
            moonSo.FindProperty("moonLight").objectReferenceValue = moonLight;
            moonSo.FindProperty("moonTransform").objectReferenceValue = moonObj.transform;
            moonSo.ApplyModifiedProperties();

            // Skybox material
            Material skyMat = new Material(Shader.Find("Universal Render Pipeline/Skybox"));
            skyMat.name = "CustomAnimeSkybox";
            string path = "Assets/Materials/CustomAnimeSkybox.mat";
            AssetDatabase.CreateAsset(skyMat, path);
            RenderSettings.skybox = skyMat;
            SerializedObject skySo = new SerializedObject(dnc);
            skySo.FindProperty("skyboxMaterial").objectReferenceValue = skyMat;
            skySo.ApplyModifiedProperties();

            // 3. Wind Controller
            GameObject windObj = CreateSystemObject("WindController");
            windObj.transform.SetParent(worldRoot.transform);
            Undo.AddComponent<WindController>(windObj);

            // 4. Particle Manager
            GameObject particleObj = CreateSystemObject("ParticleManager");
            particleObj.transform.SetParent(worldRoot.transform);
            Undo.AddComponent<ParticleManager>(particleObj);
            // Add default ParticleSystem for fireflies
            GameObject fireflies = new GameObject("Fireflies", typeof(ParticleSystem));
            fireflies.transform.SetParent(particleObj.transform);

            // 5. Camera
            GameObject camObj = Camera.main?.gameObject;
            if (camObj == null)
            {
                camObj = CreateSystemObject("MainCamera");
                camObj.transform.SetParent(systemsRoot.transform);
                Camera cam = Undo.AddComponent<Camera>(camObj);
                cam.gameObject.tag = "MainCamera";
                AudioListener listener = Undo.AddComponent<AudioListener>(camObj);
            }
            ThirdPersonCamera tpc = Undo.AddComponent<ThirdPersonCamera>(camObj);

            // 6. Audio Manager
            GameObject audioObj = CreateSystemObject("AudioManager");
            audioObj.transform.SetParent(systemsRoot.transform);
            Undo.AddComponent<AudioManager>(audioObj);

            // 7. Performance Manager
            GameObject perfObj = CreateSystemObject("PerformanceManager");
            perfObj.transform.SetParent(systemsRoot.transform);
            Undo.AddComponent<PerformanceManager>(perfObj);

            // 8. World Generator
            GameObject worldGenObj = CreateSystemObject("WorldGenerator");
            worldGenObj.transform.SetParent(worldRoot.transform);
            WorldGenerator wg = Undo.AddComponent<WorldGenerator>(worldGenObj);

            // 9. UI Canvas
            GameObject canvasObj = CreateSystemObject("GameCanvas");
            canvasObj.transform.SetParent(uiRoot.transform);
            Canvas canvas = Undo.AddComponent<Canvas>(canvasObj);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(canvasObj);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            Undo.AddComponent<GraphicRaycaster>(canvasObj);
            // UIController will need manual UI element setup in the canvas

            // Scene settings
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.7f, 0.8f, 0.9f);
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.7f);

            // Finalize
            Undo.CollapseUndoOperations(undoGroup);
            EditorUtility.SetDirty(gmObj);

            Debug.Log("[SceneInit] Scene initialized with all game systems. Set up UI elements manually.");
            EditorUtility.DisplayDialog("Scene Initialized",
                "All core systems created!\n\n" +
                "Next steps:\n" +
                "1. Set up player character (import model + components)\n" +
                "2. Set up UI (joystick, buttons) on the Canvas\n" +
                "3. Place environment objects\n" +
                "4. Configure GameManager references\n" +
                "5. Click 'Generate World' on WorldGenerator\n\n" +
                "See README.md for detailed setup guide.", "OK");
        }

        [MenuItem("Game Dreaming Fields/Apply URP Settings", false, 50)]
        public static void ApplyURPSettings()
        {
            // Find or create URP pipeline asset
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            if (guids.Length == 0)
            {
                // Create URP asset
                var pipeline = UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.Create();
                if (pipeline != null)
                {
                    string path = "Assets/Settings/URP_HighQuality.asset";
                    System.IO.Directory.CreateDirectory("Assets/Settings");
                    AssetDatabase.CreateAsset(pipeline, path);
                    guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
                }
            }

            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                var pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(path);

                if (pipeline != null)
                {
                    SerializedObject so = new SerializedObject(pipeline);

                    // Mobile-optimized settings
                    so.FindProperty("m_MSAA").intValue = 0; // No MSAA
                    so.FindProperty("m_RenderScale").floatValue = 1f;
                    so.FindProperty("m_Shadows.m_MaxShadowDistance").floatValue = 30f;
                    so.FindProperty("m_Shadows.m_CascadeCount").intValue = 1;
                    so.FindProperty("m_Shadows.m_MainLightShadowmapResolution").intValue = 1024;
                    so.FindProperty("m_Shadows.m_AdditionalLightsShadowmapResolution").intValue = 512;
                    so.FindProperty("m_Shadows.m_SoftShadowsSupported").boolValue = true;
                    so.FindProperty("m_ShadowType").intValue = 1; // Soft shadows
                    so.FindProperty("m_AdditionalLights").intValue = 1; // Per vertex
                    so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 2;
                    so.FindProperty("m_EnableLODCrossFade").boolValue = false;
                    so.FindProperty("m_UseSRPBatcher").boolValue = true;
                    so.FindProperty("m_RequireDepthTexture").boolValue = false; // Important: disable for mobile
                    so.FindProperty("m_RequireOpaqueTexture").boolValue = true; // Needed for water reflection
                    so.FindProperty("m_EnablePostProcessing").boolValue = false; // Disabled for perf (use shader-based effects)
                    so.FindProperty("m_EnableTerrainHoles").boolValue = false;
                    so.ApplyModifiedProperties();

                    // Assign to quality settings
                    for (int i = 0; i < QualitySettings.names.Length; i++)
                    {
                        QualitySettings.SetQualityLevel(i);
                        QualitySettings.renderPipeline = pipeline;
                    }

                    Debug.Log("[SceneInit] URP settings applied (mobile-optimized)");
                }
            }
        }

        [MenuItem("Game Dreaming Fields/Validate Scene", false, 100)]
        public static void ValidateScene()
        {
            bool hasGameManager = FindObjectOfType<GameManager>() != null;
            bool hasThirdPersonCamera = FindObjectOfType<ThirdPersonCamera>() != null;
            bool hasDayNightCycle = FindObjectOfType<DayNightCycle>() != null;
            bool hasWorldGenerator = FindObjectOfType<WorldGenerator>() != null;
            bool hasAudioManager = FindObjectOfType<AudioManager>() != null;
            bool hasPerformanceManager = FindObjectOfType<PerformanceManager>() != null;
            bool hasWindController = FindObjectOfType<WindController>() != null;
            bool hasPlayer = GameObject.FindGameObjectWithTag("Player") != null;

            string report = "=== Scene Validation ===\n\n";
            report += $"✅ GameManager: {(hasGameManager ? "OK" : "MISSING")}\n";
            report += $"✅ ThirdPersonCamera: {(hasThirdPersonCamera ? "OK" : "MISSING")}\n";
            report += $"✅ DayNightCycle: {(hasDayNightCycle ? "OK" : "MISSING")}\n";
            report += $"✅ WorldGenerator: {(hasWorldGenerator ? "OK" : "MISSING")}\n";
            report += $"✅ AudioManager: {(hasAudioManager ? "OK" : "MISSING")}\n";
            report += $"✅ PerformanceManager: {(hasPerformanceManager ? "OK" : "MISSING")}\n";
            report += $"✅ WindController: {(hasWindController ? "OK" : "MISSING")}\n";
            report += $"✅ Player (tagged): {(hasPlayer ? "OK" : "MISSING")}\n";

            Debug.Log(report);
            EditorUtility.DisplayDialog("Scene Validation", report, "OK");
        }

        private static GameObject CreateSystemObject(string name)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            return go;
        }
    }
}
