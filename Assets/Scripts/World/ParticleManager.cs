using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Manages ambient particle effects: fireflies at night, glowing dust,
    /// floating sparkles, and other atmospheric particles. Optimized for mobile
    /// with LOD-based particle counts.
    /// </summary>
    public class ParticleManager : MonoBehaviour
    {
        [System.Serializable]
        public class ParticleGroup
        {
            public string groupName = "Particles";
            public ParticleSystem system;
            public bool activeAtDay = true;
            public bool activeAtNight = true;
            public float emissionMultiplier = 1f;
            [Range(0f, 1f)] public float intensity = 1f;
        }

        [Header("Particle Groups")]
        [SerializeField] private ParticleGroup[] particleGroups;

        [Header("Fireflies")]
        [SerializeField] private ParticleSystem fireflySystem;
        [SerializeField] private float fireflyNightIntensity = 3f;
        [SerializeField] private float fireflyDayIntensity = 0.2f;

        [Header("Glowing Dust")]
        [SerializeField] private ParticleSystem glowDustSystem;
        [SerializeField] private float glowDustIntensity = 1f;

        [Header("Floating Sparkles")]
        [SerializeField] private ParticleSystem sparkleSystem;
        [SerializeField] private float sparkleChance = 0.05f;

        [Header("Performance")]
        [SerializeField] private int maxParticles = 500;
        [SerializeField] private ParticleSystemSimulationSpace simulationSpace = ParticleSystemSimulationSpace.World;

        // Cached emission modules
        private ParticleSystem.EmissionModule[] _emissionModules;
        private float _currentIntensity = 1f;
        private bool _isNight;

        private DayNightCycle _dayNightCycle;

        private void Awake()
        {
            CacheEmissionModules();
        }

        private void Start()
        {
            _dayNightCycle = FindObjectOfType<DayNightCycle>();

            // Set particle cap
            QualitySettings.particleRaycastBudget = maxParticles;

            if (fireflySystem != null)
            {
                var main = fireflySystem.main;
                main.simulationSpace = simulationSpace;
            }

            if (glowDustSystem != null)
            {
                var main = glowDustSystem.main;
                main.simulationSpace = simulationSpace;
            }
        }

        private void Update()
        {
            // Update based on time of day
            if (_dayNightCycle != null)
            {
                _isNight = _dayNightCycle.IsNighttime;
                UpdateFireflies(_isNight);
                UpdateParticleGroups(_isNight);
            }

            // Random sparkles
            UpdateSparkles();
        }

        private void UpdateFireflies(bool isNight)
        {
            if (fireflySystem == null) return;

            var emission = fireflySystem.emission;
            float targetRate = isNight ? fireflyNightIntensity : fireflyDayIntensity;
            float currentRate = emission.rateOverTime.constant;
            float newRate = Mathf.Lerp(currentRate, targetRate, Time.deltaTime * 2f);
            emission.rateOverTime = newRate;
        }

        private void UpdateParticleGroups(bool isNight)
        {
            foreach (var group in particleGroups)
            {
                if (group.system == null) continue;

                bool shouldBeActive = (isNight && group.activeAtNight) || (!isNight && group.activeAtDay);
                var emission = group.system.emission;

                if (shouldBeActive)
                {
                    float targetRate = group.emissionMultiplier * group.intensity;
                    float currentRate = emission.rateOverTime.constant;
                    emission.rateOverTime = Mathf.Lerp(currentRate, targetRate, Time.deltaTime * 2f);

                    if (!group.system.isPlaying)
                        group.system.Play();
                }
                else
                {
                    // Fade out
                    var rate = emission.rateOverTime;
                    rate.constant = Mathf.Lerp(rate.constant, 0f, Time.deltaTime * 3f);

                    if (rate.constant < 0.1f && group.system.isPlaying)
                        group.system.Stop();
                }
            }
        }

        private void UpdateSparkles()
        {
            if (sparkleSystem == null) return;

            if (Random.value < sparkleChance * Time.deltaTime * 10f)
            {
                var emission = sparkleSystem.emission;
                var rate = emission.rateOverTime;
                rate.constant = Mathf.Lerp(rate.constant, 10f, Time.deltaTime * 2f);
            }
        }

        private void CacheEmissionModules()
        {
            if (particleGroups == null || particleGroups.Length == 0)
            {
                // Auto-detect particle systems
                var systems = GetComponentsInChildren<ParticleSystem>();
                particleGroups = new ParticleGroup[systems.Length];
                for (int i = 0; i < systems.Length; i++)
                {
                    particleGroups[i] = new ParticleGroup
                    {
                        groupName = systems[i].name,
                        system = systems[i],
                        activeAtDay = true,
                        activeAtNight = true,
                        emissionMultiplier = 1f
                    };
                }
            }
        }

        /// <summary>
        /// Burst particles at a specific world position.
        /// </summary>
        public void BurstAtPosition(Vector3 position, int count = 10, Color? color = null)
        {
            if (sparkleSystem != null)
            {
                var emitParams = new ParticleSystem.EmitParams();
                emitParams.position = position;
                emitParams.applyShapeToPosition = true;

                if (color.HasValue)
                    emitParams.startColor = color.Value;

                sparkleSystem.Emit(emitParams, count);
            }
        }

        /// <summary>
        /// Set global particle intensity (for performance scaling).
        /// </summary>
        public void SetGlobalIntensity(float intensity)
        {
            _currentIntensity = Mathf.Clamp01(intensity);

            foreach (var group in particleGroups)
            {
                if (group.system != null)
                {
                    var emission = group.system.emission;
                    var rate = emission.rateOverTime;
                    rate.constant = rate.constant * _currentIntensity;
                    emission.rateOverTime = rate;
                }
            }
        }

        private void OnDisable()
        {
            // Stop all particle systems
            foreach (var group in particleGroups)
            {
                if (group.system != null && group.system.isPlaying)
                    group.system.Stop();
            }
        }
    }
}
