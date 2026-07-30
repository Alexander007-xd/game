using UnityEngine;
using UnityEditor;
using Game.World;

namespace Game.EditorTools
{
    /// <summary>
    /// Editor tool for building and configuring the game world.
    /// Provides buttons for terrain generation, object placement, and scene setup.
    /// </summary>
    [CustomEditor(typeof(WorldGenerator))]
    public class WorldBuilderEditor : Editor
    {
        private SerializedProperty _worldSettings;
        private SerializedProperty _playerSpawnPoint;
        private SerializedProperty _playerPrefab;
        private SerializedProperty _environmentRoot;
        private SerializedProperty _generateOnStart;
        private SerializedProperty _usePreplacedObjects;

        private bool _showTerrainSettings = true;
        private bool _showVegetationSettings = false;
        private bool _showPropsSettings = false;
        private bool _showAmbientSettings = false;

        private void OnEnable()
        {
            _worldSettings = serializedObject.FindProperty("worldSettings");
            _playerSpawnPoint = serializedObject.FindProperty("playerSpawnPoint");
            _playerPrefab = serializedObject.FindProperty("playerPrefab");
            _environmentRoot = serializedObject.FindProperty("environmentRoot");
            _generateOnStart = serializedObject.FindProperty("generateOnStart");
            _usePreplacedObjects = serializedObject.FindProperty("usePreplacedObjects");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Header
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("🌍 World Builder", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Mobile Anime Semi-Open World", EditorStyles.miniLabel);
            EditorGUILayout.Space(5);

            // Generate buttons
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("World Generation", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(_generateOnStart);
            EditorGUILayout.PropertyField(_usePreplacedObjects);

            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("🌱 Generate World", GUILayout.Height(40)))
            {
                WorldGenerator gen = (WorldGenerator)target;
                gen.EditorGenerate();
                EditorUtility.SetDirty(gen);
            }

            if (GUILayout.Button("🗑️ Clear World", GUILayout.Height(40)))
            {
                ClearWorld();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            // Quick setup buttons
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Setup Player Spawn"))
            {
                SetupPlayerSpawn();
            }
            if (GUILayout.Button("Find Interactables"))
            {
                FindAndTagInteractables();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Setup LOD Groups"))
            {
                SetupLODGroups();
            }
            if (GUILayout.Button("Validate Scene"))
            {
                ValidateScene();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            // References
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("References", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_playerSpawnPoint);
            EditorGUILayout.PropertyField(_playerPrefab);
            EditorGUILayout.PropertyField(_environmentRoot);
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(5);

            // World Settings (foldable sections)
            _showTerrainSettings = EditorGUILayout.Foldout(_showTerrainSettings, "Terrain Settings", true, EditorStyles.foldoutHeader);
            if (_showTerrainSettings)
            {
                EditorGUI.indentLevel++;
                SerializedProperty terrain = _worldSettings.FindPropertyRelative("terrainResolution");
                SerializedProperty worldSize = _worldSettings.FindPropertyRelative("worldSize");
                SerializedProperty hillHeight = _worldSettings.FindPropertyRelative("hillHeight");
                SerializedProperty hillFrequency = _worldSettings.FindPropertyRelative("hillFrequency");
                SerializedProperty flatRadius = _worldSettings.FindPropertyRelative("flatRadius");

                EditorGUILayout.PropertyField(worldSize);
                EditorGUILayout.PropertyField(terrainResolution);
                EditorGUILayout.PropertyField(hillHeight);
                EditorGUILayout.PropertyField(hillFrequency);
                EditorGUILayout.PropertyField(flatRadius);
                EditorGUI.indentLevel--;
            }

            _showVegetationSettings = EditorGUILayout.Foldout(_showVegetationSettings, "Vegetation Settings", true, EditorStyles.foldoutHeader);
            if (_showVegetationSettings)
            {
                EditorGUI.indentLevel++;
                SerializedProperty treeCount = _worldSettings.FindPropertyRelative("treeCount");
                SerializedProperty treePrefabs = _worldSettings.FindPropertyRelative("treePrefabs");
                SerializedProperty grassPrefabs = _worldSettings.FindPropertyRelative("grassPrefabs");

                EditorGUILayout.PropertyField(treeCount);
                EditorGUILayout.PropertyField(treePrefabs, true);
                EditorGUILayout.PropertyField(grassPrefabs, true);
                EditorGUI.indentLevel--;
            }

            _showPropsSettings = EditorGUILayout.Foldout(_showPropsSettings, "Props Settings", true, EditorStyles.foldoutHeader);
            if (_showPropsSettings)
            {
                EditorGUI.indentLevel++;
                SerializedProperty rockCount = _worldSettings.FindPropertyRelative("rockCount");
                SerializedProperty flowerCount = _worldSettings.FindPropertyRelative("flowerCount");
                SerializedProperty rockPrefabs = _worldSettings.FindPropertyRelative("rockPrefabs");
                SerializedProperty flowerPrefabs = _worldSettings.FindPropertyRelative("flowerPrefabs");

                EditorGUILayout.PropertyField(rockCount);
                EditorGUILayout.PropertyField(flowerCount);
                EditorGUILayout.PropertyField(rockPrefabs, true);
                EditorGUILayout.PropertyField(flowerPrefabs, true);
                EditorGUI.indentLevel--;
            }

            _showAmbientSettings = EditorGUILayout.Foldout(_showAmbientSettings, "Ambient Settings", true, EditorStyles.foldoutHeader);
            if (_showAmbientSettings)
            {
                EditorGUI.indentLevel++;
                SerializedProperty enableFog = _worldSettings.FindPropertyRelative("enableFog");
                SerializedProperty fogColor = _worldSettings.FindPropertyRelative("fogColor");
                SerializedProperty fogDensity = _worldSettings.FindPropertyRelative("fogDensity");

                EditorGUILayout.PropertyField(enableFog);
                EditorGUILayout.PropertyField(fogColor);
                EditorGUILayout.PropertyField(fogDensity);
                EditorGUI.indentLevel--;
            }

            serializedObject.ApplyModifiedProperties();

            // Info section
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Info", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("World Generator creates a semi-open world optimized for mobile.",
                EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField("Target platform: Android / iOS", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Target FPS: 30-60 on mid-range devices", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();
        }

        private void ClearWorld()
        {
            if (!EditorUtility.DisplayDialog("Clear World",
                "Remove all generated environment objects?", "Clear", "Cancel"))
                return;

            WorldGenerator gen = (WorldGenerator)target;

            // Find environment root
            Transform root = gen.transform.Find("Environment");
            if (root == null)
            {
                var envProp = serializedObject.FindProperty("environmentRoot");
                if (envProp.objectReferenceValue != null)
                    root = ((GameObject)envProp.objectReferenceValue).transform;
            }

            if (root != null)
            {
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    DestroyImmediate(root.GetChild(i).gameObject);
                }
            }

            EditorUtility.SetDirty(gen);
            Debug.Log("[WorldBuilder] Environment cleared");
        }

        private void SetupPlayerSpawn()
        {
            WorldGenerator gen = (WorldGenerator)target;
            Transform spawnT = gen.transform.Find("PlayerSpawn");

            if (spawnT == null)
            {
                GameObject spawnObj = new GameObject("PlayerSpawn");
                spawnObj.transform.SetParent(gen.transform);
                spawnObj.transform.position = Vector3.zero;
                spawnT = spawnObj.transform;
            }

            SerializedProperty prop = serializedObject.FindProperty("playerSpawnPoint");
            prop.objectReferenceValue = spawnT;
            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(gen);
            Debug.Log($"[WorldBuilder] Player spawn set at {spawnT.position}");
        }

        private void FindAndTagInteractables()
        {
            var interactables = FindObjectsOfType<Game.Interaction.InteractableObject>();
            int count = 0;

            foreach (var obj in interactables)
            {
                obj.gameObject.layer = LayerMask.NameToLayer("Interactable");
                count++;
            }

            Debug.Log($"[WorldBuilder] Tagged {count} interactable objects");
        }

        private void SetupLODGroups()
        {
            var renderers = FindObjectsOfType<MeshRenderer>();
            int count = 0;

            foreach (var renderer in renderers)
            {
                // Skip small objects or objects with LOD already
                if (renderer.GetComponent<LODGroup>() != null) continue;
                if (renderer.bounds.size.magnitude < 1f) continue;

                var lodSetup = renderer.gameObject.AddComponent<Game.Optimization.LODGroupSetup>();
                lodSetup.SetupLODs();
                count++;
            }

            Debug.Log($"[WorldBuilder] Set up LOD groups for {count} objects");
        }

        private void ValidateScene()
        {
            // Check for required components
            WorldGenerator gen = (WorldGenerator)target;

            bool hasPlayerSpawn = gen.PlayerSpawnPosition != Vector3.zero;
            bool hasPlayerPrefab = _playerPrefab.objectReferenceValue != null;
            bool hasWater = FindObjectOfType<WaterController>() != null;
            bool hasWind = FindObjectOfType<WindController>() != null;
            bool hasDayNight = FindObjectOfType<DayNightCycle>() != null;
            bool hasCamera = FindObjectOfType<CameraSystem.ThirdPersonCamera>() != null;
            bool hasUI = FindObjectOfType<UI.UIController>() != null;

            EditorUtility.DisplayDialog("Scene Validation",
                $"✅ Player Spawn: {(hasPlayerSpawn ? "OK" : "MISSING")}\n" +
                $"✅ Player Prefab: {(hasPlayerPrefab ? "OK" : "MISSING")}\n" +
                $"✅ Water: {(hasWater ? "OK" : "MISSING")}\n" +
                $"✅ Wind: {(hasWind ? "OK" : "MISSING")}\n" +
                $"✅ Day/Night: {(hasDayNight ? "OK" : "MISSING")}\n" +
                $"✅ Camera: {(hasCamera ? "OK" : "MISSING")}\n" +
                $"✅ UI: {(hasUI ? "OK" : "MISSING")}",
                "OK");
        }
    }
}
