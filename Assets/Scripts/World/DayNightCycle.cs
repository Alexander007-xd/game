using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Drives the day/night cycle with smooth transitions for lighting,
    /// sky color, fog, and celestial object positions.
    /// Optimized for mobile with pre-calculated gradient sampling.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [System.Serializable]
        public class GradientSettings
        {
            public Gradient skyColor;
            public Gradient equatorColor;
            public Gradient horizonColor;
            public Gradient fogColor;
            public Gradient ambientLight;
            public AnimationCurve fogDensity = AnimationCurve.Linear(0f, 0.02f, 1f, 0.04f);
            public AnimationCurve sunIntensity = AnimationCurve.Linear(0f, 0f, 1f, 1f);
            [Range(0f, 1f)] public float starVisibility;
            [Range(0f, 1f)] public float moonVisibility;
        }

        [Header("Time")]
        [SerializeField] private bool autoProgress = true;
        [SerializeField] private float dayDurationMinutes = 10f;
        [SerializeField] [Range(0f, 1f)] private float timeOfDay = 0.25f; // 0 = midnight, 0.25 = dawn, 0.5 = noon, 0.75 = dusk

        [Header("Celestial Bodies")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Light moonLight;
        [SerializeField] private Transform sunTransform;
        [SerializeField] private Transform moonTransform;
        [SerializeField] private float celestialBodyDistance = 1000f;

        [Header("Sky")]
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private GradientSettings dayGradients;
        [SerializeField] private GradientSettings nightGradients;

        [Header("Fog")]
        [SerializeField] private bool updateFog = true;

        [Header("Stars")]
        [SerializeField] private ParticleSystem starsParticle;
        [SerializeField] private float starFadeDuration = 2f;

        [Header("Events")]
        public System.Action<float> OnTimeChanged;
        public System.Action<bool> OnDayNightTransition; // true = day, false = night

        // Public state
        public float TimeOfDay
        {
            get => _timeOfDay;
            set
            {
                _timeOfDay = Mathf.Repeat(value, 1f);
                _needsUpdate = true;
            }
        }
        public float DayProgress { get; private set; }
        public bool IsDaytime => _timeOfDay > 0.2f && _timeOfDay < 0.8f;
        public bool IsNighttime => !IsDaytime;
        public float SunAngle => _sunAngle;

        // Internal state
        private float _timeOfDay = 0.25f;
        private float _sunAngle;
        private float _prevTimeOfDay = -1f;
        private bool _needsUpdate = true;
        private bool _wasDaytime = true;
        private ParticleSystem.EmissionModule _starEmission;
        private float _starTargetAlpha;

        private void Awake()
        {
            _timeOfDay = timeOfDay;

            if (starsParticle != null)
            {
                _starEmission = starsParticle.emission;
                _starEmission.enabled = false;
            }
        }

        private void Start()
        {
            ApplyTimeOfDay();

            if (sunLight == null)
                sunLight = GetComponent<Light>();
        }

        private void Update()
        {
            // Auto progress time
            if (autoProgress)
            {
                float speed = 1f / (dayDurationMinutes * 60f);
                _timeOfDay = Mathf.Repeat(_timeOfDay + speed * Time.deltaTime, 1f);
                _needsUpdate = true;
            }

            if (_needsUpdate)
            {
                ApplyTimeOfDay();
                _needsUpdate = false;
            }

            // Track day/night transitions
            bool isDay = IsDaytime;
            if (isDay != _wasDaytime)
            {
                _wasDaytime = isDay;
                OnDayNightTransition?.Invoke(isDay);
            }
        }

        private void ApplyTimeOfDay()
        {
            // Calculate sun angle (0-360 degrees)
            _sunAngle = _timeOfDay * 360f;
            float sunRadians = _sunAngle * Mathf.Deg2Rad;

            // Sun position in sky
            float sunHeight = Mathf.Sin(sunRadians);
            float sunHorizontal = Mathf.Cos(sunRadians);
            Vector3 sunDir = new Vector3(sunHorizontal * 0.3f, Mathf.Abs(sunHeight), sunHorizontal * 0.7f).normalized;

            // Moon opposite to sun
            Vector3 moonDir = new Vector3(-sunHorizontal * 0.1f, -sunHeight * 0.5f, -sunHorizontal * 0.7f).normalized;

            // Update celestial transforms
            if (sunTransform != null)
            {
                sunTransform.position = -sunDir * celestialBodyDistance;
                sunTransform.LookAt(Vector3.zero);
            }

            if (moonTransform != null)
            {
                moonTransform.position = -moonDir * celestialBodyDistance;
                moonTransform.LookAt(Vector3.zero);
            }

            // Day/night blend factor (0 = midnight, 0.5 = noon, 1 = midnight again)
            float dayBlend = Mathf.Clamp01(Mathf.Sin(sunRadians));
            float nightBlend = 1f - dayBlend;

            // Sun intensity
            if (sunLight != null)
            {
                float sunIntensity = dayGradients.sunIntensity.Evaluate(_timeOfDay);
                sunLight.intensity = sunIntensity;
                sunLight.enabled = sunIntensity > 0.01f;
                sunLight.transform.rotation = Quaternion.LookRotation(sunDir);

                // Shadow strength follows sun
                sunLight.shadowStrength = Mathf.Lerp(0f, 0.8f, dayBlend);
            }

            // Moon light
            if (moonLight != null)
            {
                float moonIntensity = 1f - dayBlend;
                moonLight.intensity = moonIntensity * 0.15f;
                moonLight.enabled = moonIntensity > 0.01f;
                moonLight.transform.rotation = Quaternion.LookRotation(moonDir);
            }

            // Skybox colors (blend between day and night gradients)
            if (skyboxMaterial != null)
            {
                Color skyColor = Color.Lerp(
                    nightGradients.skyColor.Evaluate(_timeOfDay),
                    dayGradients.skyColor.Evaluate(_timeOfDay),
                    dayBlend);

                Color equatorColor = Color.Lerp(
                    nightGradients.equatorColor.Evaluate(_timeOfDay),
                    dayGradients.equatorColor.Evaluate(_timeOfDay),
                    dayBlend);

                Color horizonColor = Color.Lerp(
                    nightGradients.horizonColor.Evaluate(_timeOfDay),
                    dayGradients.horizonColor.Evaluate(_timeOfDay),
                    dayBlend);

                skyboxMaterial.SetColor("_SkyColor", skyColor);
                skyboxMaterial.SetColor("_EquatorColor", equatorColor);
                skyboxMaterial.SetColor("_GroundColor", horizonColor);
                skyboxMaterial.SetFloat("_SkyBlend", dayBlend);
            }

            // Fog
            if (updateFog)
            {
                Color fogColor = Color.Lerp(
                    nightGradients.fogColor.Evaluate(_timeOfDay),
                    dayGradients.fogColor.Evaluate(_timeOfDay),
                    dayBlend);
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = Mathf.Lerp(
                    nightGradients.fogDensity.Evaluate(_timeOfDay),
                    dayGradients.fogDensity.Evaluate(_timeOfDay),
                    dayBlend);

                RenderSettings.ambientLight = Color.Lerp(
                    nightGradients.ambientLight.Evaluate(_timeOfDay),
                    dayGradients.ambientLight.Evaluate(_timeOfDay),
                    dayBlend);
            }

            // Stars
            UpdateStars(nightBlend);

            // Notify listeners
            OnTimeChanged?.Invoke(_timeOfDay);
        }

        private void UpdateStars(float intensity)
        {
            if (starsParticle == null) return;

            if (intensity > 0.1f && !_starEmission.enabled)
                _starEmission.enabled = true;
            else if (intensity <= 0.1f && _starEmission.enabled)
                _starEmission.enabled = false;

            // Adjust star alpha via rate over time
            if (_starEmission.enabled)
            {
                var rate = _starEmission.rateOverTime;
                rate.constant = Mathf.Lerp(0f, 10f, intensity);
                _starEmission.rateOverTime = rate;
            }
        }

        /// <summary>
        /// Set time of day instantly (0-1).
        /// </summary>
        public void SetTime(float time)
        {
            _timeOfDay = Mathf.Repeat(time, 1f);
            ApplyTimeOfDay();
        }

        /// <summary>
        /// Get current light color at the player's position.
        /// </summary>
        public Color GetCurrentLightColor()
        {
            float dayBlend = Mathf.Clamp01(Mathf.Sin(_timeOfDay * Mathf.PI * 2f));
            return Color.Lerp(nightGradients.ambientLight.Evaluate(_timeOfDay),
                dayGradients.ambientLight.Evaluate(_timeOfDay), dayBlend);
        }
    }
}
