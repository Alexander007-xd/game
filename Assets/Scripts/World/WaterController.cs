using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Manages water body visuals and animation. Provides configurable
    /// wave motion, reflection-like effects, and shore fade. Optimized for mobile.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshFilter))]
    public class WaterController : MonoBehaviour
    {
        [Header("Water Settings")]
        [SerializeField] private float waveSpeed = 0.5f;
        [SerializeField] private float waveHeight = 0.15f;
        [SerializeField] private float waveFrequency = 1f;
        [SerializeField] private Color shallowColor = new Color(0.3f, 0.7f, 0.9f, 0.6f);
        [SerializeField] private Color deepColor = new Color(0.1f, 0.3f, 0.6f, 0.8f);

        [Header("Reflection")]
        [SerializeField] private float reflectionIntensity = 0.3f;
        [SerializeField] private float reflectionSmoothness = 0.7f;

        [Header("Flow")]
        [SerializeField] private Vector2 flowDirection = new Vector2(0.1f, 0.05f);
        [SerializeField] private float flowSpeed = 0.2f;

        [Header("Performance")]
        [SerializeField] private int meshSubdivisions = 2; // Lower = fewer verts
        [SerializeField] private float updateInterval = 0.05f;

        // Components
        private MeshRenderer _meshRenderer;
        private MaterialPropertyBlock _waterPropertyBlock;
        private float _timeOffset;

        // Public state
        public float WaveHeight => waveHeight;
        public Vector2 FlowDirection => flowDirection;

        private void Awake()
        {
            _meshRenderer = GetComponent<MeshRenderer>();
            _waterPropertyBlock = new MaterialPropertyBlock();
            _timeOffset = Random.Range(0f, 100f);
        }

        private void Start()
        {
            // Apply water parameters to material
            UpdateWaterParameters();

            // Create water mesh with proper subdivisions
            // (mesh should be set up in editor, but we can adjust UVs here)
        }

        private void Update()
        {
            // Continuously update water animation parameters
            float time = Time.time * waveSpeed + _timeOffset;

            _meshRenderer.GetPropertyBlock(_waterPropertyBlock);

            // Wave animation
            _waterPropertyBlock.SetFloat("_WaveTime", time);
            _waterPropertyBlock.SetFloat("_WaveHeight", waveHeight);
            _waterPropertyBlock.SetFloat("_WaveFrequency", waveFrequency);

            // Flow UV animation
            Vector2 flowOffset = flowDirection * (Time.time * flowSpeed);
            _waterPropertyBlock.SetVector("_FlowOffset", new Vector4(flowOffset.x, flowOffset.y, 0f, 0f));

            // Reflection
            _waterPropertyBlock.SetFloat("_ReflectionIntensity", reflectionIntensity);

            // Colors
            _waterPropertyBlock.SetColor("_ShallowColor", shallowColor);
            _waterPropertyBlock.SetColor("_DeepColor", deepColor);

            _meshRenderer.SetPropertyBlock(_waterPropertyBlock);
        }

        private void UpdateWaterParameters()
        {
            _meshRenderer.GetPropertyBlock(_waterPropertyBlock);
            _waterPropertyBlock.SetColor("_ShallowColor", shallowColor);
            _waterPropertyBlock.SetColor("_DeepColor", deepColor);
            _waterPropertyBlock.SetFloat("_ReflectionSmoothness", reflectionSmoothness);
            _waterPropertyBlock.SetFloat("_WaveHeight", waveHeight);
            _waterPropertyBlock.SetFloat("_WaveFrequency", waveFrequency);
            _meshRenderer.SetPropertyBlock(_waterPropertyBlock);
        }

        /// <summary>
        /// Get the water height at a given world position (for buoyancy, etc.)
        /// </summary>
        public float GetWaterHeightAt(Vector3 position)
        {
            float wave1 = Mathf.Sin(position.x * waveFrequency + Time.time * waveSpeed) * waveHeight;
            float wave2 = Mathf.Cos(position.z * waveFrequency * 0.8f + Time.time * waveSpeed * 1.3f) * waveHeight * 0.5f;
            return transform.position.y + wave1 + wave2;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.5f, 1f, 0.3f);
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                Gizmos.DrawWireMesh(mf.sharedMesh, transform.position, transform.rotation, transform.lossyScale);
            }
        }
    }
}
