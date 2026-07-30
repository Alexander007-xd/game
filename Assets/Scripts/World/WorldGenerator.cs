using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    /// <summary>
    /// Procedurally generates the semi-open world environment: terrain, vegetation,
    /// water, and ambient elements. Handles world initialization and optimization setup.
    /// </summary>
    public class WorldGenerator : MonoBehaviour
    {
        [System.Serializable]
        public class WorldSettings
        {
            [Header("Terrain")]
            public Vector2 worldSize = new Vector2(200f, 200f);
            public float hillHeight = 8f;
            public float hillFrequency = 0.02f;
            public float flatRadius = 20f; // Flat area around spawn
            public int terrainResolution = 64; // Vertices per axis (low for mobile)

            [Header("Water")]
            public float waterHeight = 0.5f;
            public bool autoPlaceWater = true;

            [Header("Vegetation")]
            public int treeCount = 80;
            public float treeSpacing = 4f;
            public int grassPatchCount = 200;
            public GameObject[] treePrefabs;
            public GameObject[] grassPrefabs;

            [Header("Props")]
            public int rockCount = 30;
            public int flowerCount = 50;
            public GameObject[] rockPrefabs;
            public GameObject[] flowerPrefabs;

            [Header("Ambient")]
            public bool enableFog = true;
            public Color fogColor = new Color(0.7f, 0.8f, 0.9f, 0.5f);
            public float fogDensity = 0.008f;
        }

        [Header("World Settings")]
        [SerializeField] private WorldSettings worldSettings;

        [Header("References")]
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private Transform environmentRoot;

        [Header("Generate on Start")]
        [SerializeField] private bool generateOnStart = false;
        [SerializeField] private bool usePreplacedObjects = false;

        // Generated
        public Vector3 PlayerSpawnPosition =>
            playerSpawnPoint != null ? playerSpawnPoint.position : Vector3.zero;

        private void Start()
        {
            if (generateOnStart)
            {
                GenerateWorld();
            }
            else
            {
                // Just configure rendering settings
                ConfigureRenderingSettings();
            }
        }

        /// <summary>
        /// Full world generation (call from editor or Start).
        /// </summary>
        public void GenerateWorld()
        {
            if (environmentRoot == null)
            {
                GameObject root = new GameObject("Environment");
                environmentRoot = root.transform;
            }

            // Clear existing
            ClearEnvironment();

            // Setup rendering
            ConfigureRenderingSettings();

            // Generate terrain
            if (usePreplacedObjects)
            {
                // Use existing scene objects
                SpawnPreplacedContent();
            }
            else
            {
                GenerateTerrain();
                GenerateWater();
                GenerateVegetation();
                GenerateProps();
            }

            // Setup ambient systems
            SetupAmbientSystems();

            Debug.Log("[WorldGenerator] World generation complete");
        }

        private void ConfigureRenderingSettings()
        {
            // Fog
            if (worldSettings.enableFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = worldSettings.fogColor;
                RenderSettings.fogDensity = worldSettings.fogDensity;
            }
            else
            {
                RenderSettings.fog = false;
            }

            // Ambient light
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.7f);

            // Default reflection
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            // Quality settings
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowDistance = 30f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.particleRaycastBudget = 200;
            QualitySettings.lodBias = 0.7f;
            QualitySettings.maximumLODLevel = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        }

        private void ClearEnvironment()
        {
            if (environmentRoot == null) return;

            // Remove procedurally generated children
            for (int i = environmentRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = environmentRoot.GetChild(i);
                if (child != null && child.gameObject.scene.isLoaded)
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private void GenerateTerrain()
        {
            // Create terrain using a simple mesh with height
            GameObject terrainObj = new GameObject("Terrain");
            terrainObj.transform.SetParent(environmentRoot);
            terrainObj.layer = LayerMask.NameToLayer("Ground");
            terrainObj.isStatic = true;

            MeshFilter mf = terrainObj.AddComponent<MeshFilter>();
            MeshRenderer mr = terrainObj.AddComponent<MeshRenderer>();
            MeshCollider mc = terrainObj.AddComponent<MeshCollider>();

            Mesh terrainMesh = GenerateTerrainMesh();
            mf.sharedMesh = terrainMesh;
            mc.sharedMesh = terrainMesh;

            // Create default terrain material
            Material terrainMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            terrainMat.SetColor("_BaseColor", new Color(0.35f, 0.55f, 0.3f));
            terrainMat.SetFloat("_Metallic", 0f);
            terrainMat.SetFloat("_Smoothness", 0.2f);
            mr.sharedMaterial = terrainMat;

            // Add grass renderer as overlay
            GameObject grassOverlay = GameObject.CreatePrimitive(PrimitiveType.Plane);
            grassOverlay.name = "GrassOverlay";
            grassOverlay.transform.SetParent(environmentRoot);
            grassOverlay.transform.position = new Vector3(0f, 0.05f, 0f);
            grassOverlay.transform.localScale = Vector3.one * worldSettings.worldSize.x / 10f;
            grassOverlay.isStatic = true;

            // Grass material
            Material grassMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            grassMat.SetColor("_BaseColor", new Color(0.3f, 0.65f, 0.25f));
            grassMat.SetFloat("_Metallic", 0f);
            grassMat.SetFloat("_Smoothness", 0.1f);
            grassOverlay.GetComponent<MeshRenderer>().sharedMaterial = grassMat;

            // Remove collider from grass overlay
            DestroyImmediate(grassOverlay.GetComponent<Collider>());
        }

        private Mesh GenerateTerrainMesh()
        {
            int res = worldSettings.terrainResolution;
            Vector2 size = worldSettings.worldSize;
            float halfW = size.x / 2f;
            float halfH = size.y / 2f;
            float stepX = size.x / (res - 1);
            float stepZ = size.y / (res - 1);

            Vector3[] vertices = new Vector3[res * res];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[(res - 1) * (res - 1) * 6];

            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    float worldX = -halfW + x * stepX;
                    float worldZ = -halfH + z * stepZ;

                    // Height calculation with noise
                    float height = GetTerrainHeight(worldX, worldZ);

                    int idx = z * res + x;
                    vertices[idx] = new Vector3(worldX, height, worldZ);
                    uvs[idx] = new Vector2((float)x / (res - 1), (float)z / (res - 1));
                }
            }

            int triIdx = 0;
            for (int z = 0; z < res - 1; z++)
            {
                for (int x = 0; x < res - 1; x++)
                {
                    int a = z * res + x;
                    int b = z * res + x + 1;
                    int c = (z + 1) * res + x;
                    int d = (z + 1) * res + x + 1;

                    triangles[triIdx++] = a;
                    triangles[triIdx++] = c;
                    triangles[triIdx++] = b;

                    triangles[triIdx++] = b;
                    triangles[triIdx++] = c;
                    triangles[triIdx++] = d;
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private float GetTerrainHeight(float x, float z)
        {
            float distFromCenter = Mathf.Sqrt(x * x + z * z);

            // Flat spawn area
            if (distFromCenter < worldSettings.flatRadius)
            {
                return Mathf.Lerp(0f, GetNoiseHeight(x, z), distFromCenter / worldSettings.flatRadius);
            }

            return GetNoiseHeight(x, z);
        }

        private float GetNoiseHeight(float x, float z)
        {
            float freq = worldSettings.hillFrequency;
            float h1 = Mathf.PerlinNoise(x * freq + 0.5f, z * freq + 0.5f) - 0.5f;
            float h2 = Mathf.PerlinNoise(x * freq * 2.3f + 10f, z * freq * 2.3f + 10f) - 0.5f;
            float h3 = Mathf.PerlinNoise(x * freq * 4.7f + 50f, z * freq * 4.7f + 50f) - 0.5f;

            return (h1 * 1f + h2 * 0.4f + h3 * 0.15f) * worldSettings.hillHeight;
        }

        private void GenerateWater()
        {
            if (!worldSettings.autoPlaceWater) return;

            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.SetParent(environmentRoot);
            water.transform.position = new Vector3(0f, worldSettings.waterHeight, 0f);
            water.transform.localScale = Vector3.one * worldSettings.worldSize.x / 10f * 0.5f;
            water.isStatic = true;

            // Remove collider (or make it a trigger)
            Collider col = water.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
                col.gameObject.layer = LayerMask.NameToLayer("Water");
            }

            // Water material
            Material waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            waterMat.SetColor("_BaseColor", new Color(0.2f, 0.5f, 0.8f, 0.6f));
            waterMat.SetFloat("_Metallic", 0.3f);
            waterMat.SetFloat("_Smoothness", 0.8f);
            waterMat.SetFloat("_SurfaceType", 1f); // Transparent
            waterMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            waterMat.renderQueue = 3000;
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;

            // Add WaterController
            water.AddComponent<WaterController>();
        }

        private void GenerateVegetation()
        {
            if (worldSettings.treePrefabs == null || worldSettings.treePrefabs.Length == 0) return;

            int placed = 0;
            int attempts = 0;
            int maxAttempts = worldSettings.treeCount * 10;
            float halfW = worldSettings.worldSize.x / 2f;
            float halfH = worldSettings.worldSize.y / 2f;

            while (placed < worldSettings.treeCount && attempts < maxAttempts)
            {
                attempts++;
                float x = Random.Range(-halfW + 2f, halfW - 2f);
                float z = Random.Range(-halfH + 2f, halfH - 2f);

                // Avoid spawn area
                float distFromSpawn = Mathf.Sqrt(x * x + z * z);
                if (distFromSpawn < worldSettings.flatRadius + 2f) continue;

                // Check spacing
                bool tooClose = false;
                // (simplified check - in production use spatial grid)

                if (!tooClose)
                {
                    GameObject prefab = worldSettings.treePrefabs[Random.Range(0, worldSettings.treePrefabs.Length)];
                    float height = GetTerrainHeight(x, z);
                    Vector3 pos = new Vector3(x, height, z);

                    GameObject tree = Instantiate(prefab, pos, Quaternion.identity, environmentRoot);
                    tree.transform.localScale *= Random.Range(0.7f, 1.3f);
                    tree.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    tree.isStatic = true;

                    placed++;
                }
            }

            Debug.Log($"[WorldGenerator] Placed {placed} trees");
        }

        private void GenerateProps()
        {
            // Rocks
            if (worldSettings.rockPrefabs != null && worldSettings.rockPrefabs.Length > 0)
            {
                for (int i = 0; i < worldSettings.rockCount; i++)
                {
                    float halfW = worldSettings.worldSize.x / 2f - 3f;
                    float halfH = worldSettings.worldSize.y / 2f - 3f;
                    float x = Random.Range(-halfW, halfW);
                    float z = Random.Range(-halfH, halfH);

                    float height = GetTerrainHeight(x, z);
                    Vector3 pos = new Vector3(x, height, z);

                    GameObject prefab = worldSettings.rockPrefabs[Random.Range(0, worldSettings.rockPrefabs.Length)];
                    GameObject rock = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), environmentRoot);
                    rock.transform.localScale *= Random.Range(0.5f, 1.5f);
                    rock.isStatic = true;
                }
            }

            // Flowers
            if (worldSettings.flowerPrefabs != null && worldSettings.flowerPrefabs.Length > 0)
            {
                for (int i = 0; i < worldSettings.flowerCount; i++)
                {
                    float halfW = worldSettings.worldSize.x / 2f - 5f;
                    float halfH = worldSettings.worldSize.y / 2f - 5f;
                    float x = Random.Range(-halfW, halfW);
                    float z = Random.Range(-halfH, halfH);

                    float height = GetTerrainHeight(x, z);
                    Vector3 pos = new Vector3(x, height, z);

                    // Avoid water
                    if (height < worldSettings.waterHeight) continue;

                    GameObject prefab = worldSettings.flowerPrefabs[Random.Range(0, worldSettings.flowerPrefabs.Length)];
                    GameObject flower = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), environmentRoot);
                    flower.transform.localScale *= Random.Range(0.8f, 1.2f);
                    flower.isStatic = true;
                }
            }
        }

        private void SpawnPreplacedContent()
        {
            // Find and organize pre-placed objects in the scene
            Debug.Log("[WorldGenerator] Using pre-placed content");
        }

        private void SetupAmbientSystems()
        {
            // Add WindController if not present
            if (FindObjectOfType<WindController>() == null)
            {
                GameObject windObj = new GameObject("WindController");
                windObj.transform.SetParent(environmentRoot);
                windObj.AddComponent<WindController>();
            }

            // Add ParticleManager if not present
            if (FindObjectOfType<ParticleManager>() == null)
            {
                GameObject particlesObj = new GameObject("ParticleManager");
                particlesObj.transform.SetParent(environmentRoot);
                particlesObj.AddComponent<ParticleManager>();
            }
        }

        /// <summary>
        /// Editor force-generate.
        /// </summary>
        public void EditorGenerate()
        {
            generateOnStart = false;
            GenerateWorld();
        }

        private void OnDrawGizmosSelected()
        {
            // Show world bounds
            Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.15f);
            Vector3 center = transform.position;
            Vector3 size = new Vector3(worldSettings.worldSize.x, 0.5f, worldSettings.worldSize.y);
            Gizmos.DrawWireCube(center, size);

            // Show flat spawn radius
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(center, worldSettings.flatRadius);
        }
    }
}
