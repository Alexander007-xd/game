using UnityEngine;

namespace Game.Optimization
{
    /// <summary>
    /// Utility for setting up LOD groups on environment objects.
    /// Provides automatic LOD generation and culling for mobile optimization.
    /// </summary>
    [RequireComponent(typeof(LODGroup))]
    public class LODGroupSetup : MonoBehaviour
    {
        [System.Serializable]
        public class LODLevel
        {
            public float screenRelativeTransitionHeight = 0.5f;
            public bool cullAtThisLevel = false;

            [Header("Mesh Simplification")]
            public float simplifyPercent = 1f;
            public bool skipForSkinnedMeshes = false;
        }

        [Header("LOD Configuration")]
        [SerializeField] private LODLevel[] levels = new LODLevel[]
        {
            new LODLevel { screenRelativeTransitionHeight = 0.6f, simplifyPercent = 1f },
            new LODLevel { screenRelativeTransitionHeight = 0.3f, simplifyPercent = 0.5f },
            new LODLevel { screenRelativeTransitionHeight = 0.1f, simplifyPercent = 0.2f },
            new LODLevel { screenRelativeTransitionHeight = 0.01f, simplifyPercent = 0f, cullAtThisLevel = true }
        };

        [Header("Settings")]
        [SerializeField] private bool generateOnStart = true;
        [SerializeField] private bool includeChildren = true;

        private LODGroup _lodGroup;
        private Renderer[] _renderers;

        private void Start()
        {
            if (generateOnStart)
                SetupLODs();
        }

        /// <summary>
        /// Generate LOD levels for this object.
        /// </summary>
        public void SetupLODs()
        {
            _lodGroup = GetComponent<LODGroup>();

            if (_lodGroup == null)
                _lodGroup = gameObject.AddComponent<LODGroup>();

            // Gather renderers
            if (includeChildren)
                _renderers = GetComponentsInChildren<Renderer>();
            else
                _renderers = GetComponents<Renderer>();

            if (_renderers == null || _renderers.Length == 0)
            {
                Debug.LogWarning($"[LODGroupSetup] No renderers found on {gameObject.name}", gameObject);
                return;
            }

            LOD[] lods = new LOD[levels.Length];

            for (int i = 0; i < levels.Length; i++)
            {
                LODLevel config = levels[i];

                if (config.cullAtThisLevel)
                {
                    // Culling level
                    lods[i] = new LOD(config.screenRelativeTransitionHeight, new Renderer[0]);
                }
                else
                {
                    // Use original renderers for all non-culled levels
                    // (actual mesh simplification would require MeshBaker or similar)
                    lods[i] = new LOD(
                        config.screenRelativeTransitionHeight,
                        _renderers,
                        config.simplifyPercent
                    );
                }
            }

            _lodGroup.SetLODs(lods);
            _lodGroup.RecalculateBounds();
            _lodGroup.animateCrossFading = false;
            _lodGroup.fadeMode = LODFadeMode.None;

            Debug.Log($"[LODGroupSetup] Set up {levels.Length} LOD levels for {gameObject.name}", gameObject);
        }

        /// <summary>
        /// Remove LOD group and restore full detail.
        /// </summary>
        public void RemoveLODs()
        {
            if (_lodGroup != null)
            {
                DestroyImmediate(_lodGroup);
            }
        }

        /// <summary>
        /// Calculate the optimal LOD bias for this object based on its screen size.
        /// </summary>
        public float CalculateOptimalBias()
        {
            if (_renderers == null || _renderers.Length == 0)
                return 1f;

            Bounds bounds = _renderers[0].bounds;
            foreach (var r in _renderers)
            {
                bounds.Encapsulate(r.bounds);
            }

            float maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            return Mathf.Clamp(50f / maxSize, 0.3f, 2f);
        }

        /// <summary>
        /// Set up LOD for a specific renderer at given distance.
        /// </summary>
        public static void SetupDistanceCulling(Renderer renderer, float cullDistance)
        {
            GameObject go = renderer.gameObject;
            LODGroup group = go.GetComponent<LODGroup>();
            if (group == null)
                group = go.AddComponent<LODGroup>();

            group.SetLODs(new LOD[]
            {
                new LOD(1f, new Renderer[] { renderer }),
                new LOD(0f, new Renderer[0]) // Cull
            });

            // Set the culling distance via the last LOD's screenRelativeTransitionHeight
            // Convert world distance to screen-relative
            float screenRelative = Mathf.Clamp01(1f / (cullDistance * 0.01f));
            group.SetLODs(new LOD[]
            {
                new LOD(1f, new Renderer[] { renderer }),
                new LOD(screenRelative, new Renderer[0])
            });
        }
    }
}
