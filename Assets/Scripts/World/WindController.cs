using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Controls wind animation for grass, trees, and other vegetation.
    /// Uses Perlin noise for natural variation and sends wind parameters to shaders.
    /// </summary>
    public class WindController : MonoBehaviour
    {
        [System.Serializable]
        public class WindSettings
        {
            [Header("Wind Properties")]
            public float windSpeed = 1f;
            public float windStrength = 0.5f;
            public float windGustStrength = 0.3f;
            public AnimationCurve gustCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        [Header("Wind Settings")]
        [SerializeField] private WindSettings dayWind;
        [SerializeField] private WindSettings nightWind;
        [SerializeField] private float globalWindSpeed = 1f;

        [Header("Wind Zones")]
        [SerializeField] private bool enableGusts = true;
        [SerializeField] private float gustInterval = 5f;
        [SerializeField] private float gustDuration = 2f;
        [SerializeField] private float gustStrengthMultiplier = 2f;

        [Header("Shaders")]
        [SerializeField] private string windDirectionParam = "_WindDirection";
        [SerializeField] private string windStrengthParam = "_WindStrength";
        [SerializeField] private string windSpeedParam = "_WindSpeed";

        // Current wind state
        public Vector2 WindDirection { get; private set; }
        public float CurrentStrength { get; private set; }
        public float CurrentSpeed { get; private set; }

        // Internal
        private float _windAngle;
        private float _gustTimer;
        private bool _isGusting;
        private float _gustLerp;
        private float _gustStartTime;
        private float _noiseOffset;

        private void Start()
        {
            _noiseOffset = Random.Range(0f, 100f);
            _windAngle = Random.Range(0f, 360f);

            if (dayWind == null)
            {
                dayWind = new WindSettings
                {
                    windSpeed = 1f,
                    windStrength = 0.5f,
                    windGustStrength = 0.3f,
                    gustCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f)
                };
            }

            if (nightWind == null)
            {
                nightWind = new WindSettings
                {
                    windSpeed = 0.5f,
                    windStrength = 0.2f,
                    windGustStrength = 0.1f,
                    gustCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f)
                };
            }
        }

        private void Update()
        {
            // Wind direction slowly rotates using noise
            float noise = Mathf.PerlinNoise(Time.time * 0.02f + _noiseOffset, 0.5f);
            _windAngle += (noise - 0.5f) * Time.deltaTime * 5f;

            Vector2 windDir = new Vector2(
                Mathf.Cos(_windAngle * Mathf.Deg2Rad),
                Mathf.Sin(_windAngle * Mathf.Deg2Rad)
            );
            WindDirection = windDir.normalized;

            // Gust system
            UpdateGusts();

            // Calculate final wind strength
            CurrentStrength = Mathf.Lerp(dayWind.windStrength, nightWind.windStrength, 0f); // Simplified
            CurrentSpeed = Mathf.Lerp(dayWind.windSpeed, nightWind.windSpeed, 0f);

            if (_isGusting)
            {
                float gustProgress = (Time.time - _gustStartTime) / gustDuration;
                float gustFactor = dayWind.gustCurve.Evaluate(Mathf.Clamp01(gustProgress));
                CurrentStrength += dayWind.windGustStrength * gustFactor * gustStrengthMultiplier;
            }

            CurrentStrength *= globalWindSpeed;

            // Send to shaders
            Shader.SetGlobalVector(windDirectionParam, new Vector4(WindDirection.x, 0f, WindDirection.y, 0f));
            Shader.SetGlobalFloat(windStrengthParam, CurrentStrength);
            Shader.SetGlobalFloat(windSpeedParam, CurrentSpeed);
        }

        private void UpdateGusts()
        {
            if (!enableGusts) return;

            _gustTimer += Time.deltaTime;

            if (!_isGusting && _gustTimer >= gustInterval)
            {
                _isGusting = true;
                _gustStartTime = Time.time;
                _gustTimer = 0f;
            }

            if (_isGusting && Time.time >= _gustStartTime + gustDuration)
            {
                _isGusting = false;
            }
        }

        /// <summary>
        /// Get combined wind influence at a position (for tree sway, grass, etc.)
        /// </summary>
        public Vector3 GetWindForceAtPosition(Vector3 position)
        {
            float noiseX = Mathf.PerlinNoise(position.x * 0.1f + Time.time * 0.1f, position.z * 0.1f);
            float noiseZ = Mathf.PerlinNoise(position.x * 0.1f, position.z * 0.1f + Time.time * 0.1f);

            Vector3 windForce = new Vector3(
                WindDirection.x * CurrentStrength + (noiseX - 0.5f) * 0.2f,
                0f,
                WindDirection.y * CurrentStrength + (noiseZ - 0.5f) * 0.2f
            );

            return windForce * CurrentSpeed;
        }
    }
}
