using UnityEngine;

namespace Game.Optimization
{
    /// <summary>
    /// Manages performance on mobile devices: dynamic resolution, quality levels,
    /// LOD bias, and FPS targeting. Automatically detects device capability.
    /// </summary>
    public class PerformanceManager : MonoBehaviour
    {
        [System.Serializable]
        public class PerformanceLevel
        {
            public string levelName = "Default";
            public float resolutionScale = 1f;
            public float lodBias = 1f;
            public int maxPixelLights = 4;
            public int shadowResolution = 512;
            public float shadowDistance = 40f;
            public int particleCap = 500;
            public bool enablePostProcessing = true;
            public bool enableShadows = true;
            public bool enableSoftParticles = false;
        }

        [Header("Performance Levels")]
        [SerializeField] private PerformanceLevel highQuality;
        [SerializeField] private PerformanceLevel mediumQuality;
        [SerializeField] private PerformanceLevel lowQuality;
        [SerializeField] private PerformanceLevel veryLowQuality;

        [Header("Dynamic Resolution")]
        [SerializeField] private bool enableDynamicResolution = true;
        [SerializeField] private float targetFrameRate = 30f;
        [SerializeField] private float minResolutionScale = 0.5f;
        [SerializeField] private float maxResolutionScale = 1f;
        [SerializeField] private float scaleChangeSpeed = 0.1f;

        [Header("Monitoring")]
        [SerializeField] private bool showFPS = false;
        [SerializeField] private bool logPerformance = false;

        [Header("Optimization")]
        [SerializeField] private bool cullTransparentMeshes = true;
        [SerializeField] private bool skipFramesWhenInvisible = false;
        [SerializeField] private int maxUpdateRate = 60;

        // Current state
        public PerformanceLevel CurrentLevel { get; private set; }
        public float CurrentResolutionScale { get; private set; } = 1f;
        public int FPS { get; private set; }
        public bool IsLowPerformance => _averageFPS < targetFrameRate * 0.8f;

        // Internal
        private float[] _frameTimes;
        private int _frameIndex;
        private float _averageFPS;
        private float _currentScale;
        private float _targetScale;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private float _accumulatedTime;
        private int _frameCount;

        private void Awake()
        {
            _frameTimes = new float[30];
            _currentScale = 1f;
            _targetScale = 1f;
        }

        private void Start()
        {
            // Set target frame rate
            Application.targetFrameRate = maxUpdateRate;
            QualitySettings.vSyncCount = 0;

            // Auto-detect quality level
            PerformanceLevel detectedLevel = DetectPerformanceLevel();
            ApplyPerformanceLevel(detectedLevel);

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
        }

        private void Update()
        {
            // FPS calculation
            _accumulatedTime += Time.unscaledDeltaTime;
            _frameCount++;

            if (_accumulatedTime >= 0.5f)
            {
                FPS = Mathf.RoundToInt(_frameCount / _accumulatedTime);
                _frameCount = 0;
                _accumulatedTime = 0f;
            }

            // Track frame times
            _frameTimes[_frameIndex % _frameTimes.Length] = Time.unscaledDeltaTime;
            _frameIndex++;

            // Calculate average FPS
            float sum = 0f;
            int count = Mathf.Min(_frameIndex, _frameTimes.Length);
            for (int i = 0; i < count; i++)
                sum += _frameTimes[i];
            _averageFPS = count > 0 ? 1f / (sum / count) : 0f;

            // Dynamic resolution scaling
            if (enableDynamicResolution)
            {
                UpdateDynamicResolution();
            }
        }

        private PerformanceLevel DetectPerformanceLevel()
        {
            int memorySize = SystemInfo.systemMemorySize;
            int graphicsMemory = SystemInfo.graphicsMemorySize;
            string deviceName = SystemInfo.graphicsDeviceName.ToLower();
            int processorCount = SystemInfo.processorCount;

            bool isLowEnd = memorySize <= 2048 || graphicsMemory <= 256 ||
                           deviceName.Contains("adreno 5") ||
                           deviceName.Contains("mali-400") ||
                           deviceName.Contains("powervr sgx");

            bool isHighEnd = memorySize >= 4096 && graphicsMemory >= 1024 &&
                            (deviceName.Contains("adreno 6") ||
                             deviceName.Contains("mali-g") ||
                             deviceName.Contains("apple a13") ||
                             deviceName.Contains("apple a14") ||
                             deviceName.Contains("apple a15") ||
                             deviceName.Contains("apple a16") ||
                             deviceName.Contains("apple m"));

            if (isLowEnd)
                return veryLowQuality ?? lowQuality;

            if (isHighEnd)
                return highQuality;

            if (memorySize >= 3072 || processorCount >= 8)
                return mediumQuality;

            return lowQuality;
        }

        public void ApplyPerformanceLevel(PerformanceLevel level)
        {
            CurrentLevel = level;

            // Resolution scale
            _currentScale = level.resolutionScale;
            _targetScale = level.resolutionScale;
            SetResolutionScale(level.resolutionScale);

            // LOD bias
            QualitySettings.lodBias = level.lodBias;

            // Quality settings
            QualitySettings.maxPixelLights = level.maxPixelLights;
            QualitySettings.masterTextureLimit = level.resolutionScale < 0.7f ? 1 : 0;

            // Shadows
            QualitySettings.shadows = level.enableShadows ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowResolution = (ShadowResolution)System.Math.Min(
                (int)ShadowResolution.High, level.shadowResolution / 256 + 1);
            QualitySettings.shadowDistance = level.shadowDistance;

            // Particles
            QualitySettings.particleRaycastBudget = level.particleCap;

            // Anisotropic filtering
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;

            Debug.Log($"[PerformanceManager] Applied level: {level.levelName}");
        }

        private void UpdateDynamicResolution()
        {
            if (_averageFPS < targetFrameRate * 0.8f)
            {
                // Performance too low - decrease resolution
                _targetScale = Mathf.Max(_targetScale - scaleChangeSpeed * Time.deltaTime, minResolutionScale);
            }
            else if (_averageFPS > targetFrameRate * 1.2f && _currentScale < maxResolutionScale)
            {
                // Running well - increase resolution
                _targetScale = Mathf.Min(_targetScale + scaleChangeSpeed * Time.deltaTime * 0.5f, maxResolutionScale);
            }

            // Smoothly apply scale
            _currentScale = Mathf.Lerp(_currentScale, _targetScale, Time.deltaTime * 2f);
            SetResolutionScale(_currentScale);
        }

        private void SetResolutionScale(float scale)
        {
            CurrentResolutionScale = scale;
            // Apply via ScalableBufferManager
            ScalableBufferManager.ResizeBuffers(scale, scale);
        }

        /// <summary>
        /// Set quality level by index (0=very low, 1=low, 2=medium, 3=high).
        /// </summary>
        public void SetQualityLevel(int level)
        {
            switch (level)
            {
                case 0: ApplyPerformanceLevel(veryLowQuality); break;
                case 1: ApplyPerformanceLevel(lowQuality); break;
                case 2: ApplyPerformanceLevel(mediumQuality); break;
                case 3: ApplyPerformanceLevel(highQuality); break;
                default: ApplyPerformanceLevel(mediumQuality); break;
            }
        }

        /// <summary>
        /// Force an immediate garbage collection and memory cleanup.
        /// </summary>
        public void CollectGarbage()
        {
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }

        private void OnGUI()
        {
            if (!showFPS) return;

            GUIStyle style = new GUIStyle();
            style.fontSize = 24;
            style.normal.textColor = IsLowPerformance ? Color.red : Color.green;

            GUI.Label(new Rect(10, 10, 200, 40),
                $"FPS: {FPS} | Scale: {CurrentResolutionScale:F2}", style);
        }
    }
}
