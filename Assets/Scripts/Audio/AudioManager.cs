using UnityEngine;
using System.Collections.Generic;

namespace Game.Audio
{
    /// <summary>
    /// Manages all game audio: background music, ambient layers, SFX.
    /// Supports crossfade, dynamic mixing, and mobile-optimized streaming.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [System.Serializable]
        public class AudioLayer
        {
            public string layerName = "Ambient";
            public AudioSource source;
            public AudioClip clip;
            public float baseVolume = 0.5f;
            public bool loop = true;
            public bool playOnStart = false;
        }

        [System.Serializable]
        public class SFXGroup
        {
            public string groupName = "SFX";
            public AudioClip[] clips;
            public float baseVolume = 0.7f;
            public float pitchVariation = 0.1f;
            public int poolSize = 5;
        }

        [Header("Music")]
        [SerializeField] private AudioSource musicSourceA;
        [SerializeField] private AudioSource musicSourceB;
        [SerializeField] private AudioClip[] musicTracks;
        [SerializeField] private float musicVolume = 0.4f;
        [SerializeField] private float crossfadeDuration = 3f;
        [SerializeField] private bool shuffleMusic = true;

        [Header("Ambient Layers")]
        [SerializeField] private AudioLayer[] ambientLayers;

        [Header("SFX")]
        [SerializeField] private SFXGroup[] sfxGroups;
        [SerializeField] private Transform sfxPoolParent;

        [Header("Mixer")]
        [SerializeField] [Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField] [Range(0f, 1f)] private float musicVolumeMultiplier = 1f;
        [SerializeField] [Range(0f, 1f)] private float sfxVolumeMultiplier = 1f;
        [SerializeField] [Range(0f, 1f)] private float ambientVolumeMultiplier = 1f;

        [Header("Optimization")]
        [SerializeField] private int maxSFXInstances = 12;
        [SerializeField] private float sfxFadeTime = 0.15f;

        // Singleton
        public static AudioManager Instance { get; private set; }

        // State
        private bool _isCrossfading;
        private float _crossfadeProgress;
        private bool _musicSourceAIsActive = true;
        private int _currentTrackIndex = -1;
        private List<int> _playedTrackIndices;
        private Queue<AudioSource> _sfxPool;
        private Dictionary<string, SFXGroup> _sfxGroupMap;
        private float _dayAmbientVolume = 1f;
        private float _nightAmbientVolume = 0.7f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeSFXPool();
            InitializeGroupMap();
            _playedTrackIndices = new List<int>();
        }

        private void Start()
        {
            // Start ambient layers
            foreach (var layer in ambientLayers)
            {
                if (layer.playOnStart && layer.source != null && layer.clip != null)
                {
                    layer.source.clip = layer.clip;
                    layer.source.loop = layer.loop;
                    layer.source.volume = layer.baseVolume * ambientVolumeMultiplier * masterVolume;
                    layer.source.Play();
                }
            }

            // Start music
            PlayNextTrack();
        }

        private void Update()
        {
            // Handle music crossfade
            if (_isCrossfading)
            {
                _crossfadeProgress += Time.deltaTime / crossfadeDuration;

                if (_musicSourceAIsActive)
                {
                    musicSourceA.volume = Mathf.Lerp(musicVolume * musicVolumeMultiplier * masterVolume, 0f, _crossfadeProgress);
                    musicSourceB.volume = Mathf.Lerp(0f, musicVolume * musicVolumeMultiplier * masterVolume, _crossfadeProgress);
                }
                else
                {
                    musicSourceB.volume = Mathf.Lerp(musicVolume * musicVolumeMultiplier * masterVolume, 0f, _crossfadeProgress);
                    musicSourceA.volume = Mathf.Lerp(0f, musicVolume * musicVolumeMultiplier * masterVolume, _crossfadeProgress);
                }

                if (_crossfadeProgress >= 1f)
                {
                    _isCrossfading = false;
                    if (_musicSourceAIsActive)
                    {
                        musicSourceA.Stop();
                        _musicSourceAIsActive = false;
                    }
                    else
                    {
                        musicSourceB.Stop();
                        _musicSourceAIsActive = true;
                    }

                    // Schedule next track if current one is ending
                    AudioSource activeSource = _musicSourceAIsActive ? musicSourceA : musicSourceB;
                    if (!activeSource.isPlaying)
                    {
                        Invoke(nameof(PlayNextTrack), 2f);
                    }
                }
            }

            // Check if current track ended
            if (!_isCrossfading)
            {
                AudioSource activeSource = _musicSourceAIsActive ? musicSourceA : musicSourceB;
                if (!activeSource.isPlaying && musicTracks.Length > 0)
                {
                    PlayNextTrack();
                }
            }

            // Update ambient volumes based on time of day
            UpdateAmbientVolumes();
        }

        #region Music

        /// <summary>
        /// Play a specific music track by index.
        /// </summary>
        public void PlayMusic(int trackIndex)
        {
            if (trackIndex < 0 || trackIndex >= musicTracks.Length) return;
            if (trackIndex == _currentTrackIndex) return;

            _currentTrackIndex = trackIndex;
            AudioClip clip = musicTracks[trackIndex];

            if (_musicSourceAIsActive)
            {
                musicSourceB.clip = clip;
                musicSourceB.Play();
            }
            else
            {
                musicSourceA.clip = clip;
                musicSourceA.Play();
            }

            _isCrossfading = true;
            _crossfadeProgress = 0f;
        }

        /// <summary>
        /// Play next track (sequential or shuffled).
        /// </summary>
        public void PlayNextTrack()
        {
            if (musicTracks.Length == 0) return;

            int nextIndex;

            if (shuffleMusic)
            {
                // Shuffle mode - avoid repeating until all played
                if (_playedTrackIndices.Count >= musicTracks.Length)
                    _playedTrackIndices.Clear();

                do
                {
                    nextIndex = Random.Range(0, musicTracks.Length);
                } while (_playedTrackIndices.Contains(nextIndex) && _playedTrackIndices.Count < musicTracks.Length);

                _playedTrackIndices.Add(nextIndex);
            }
            else
            {
                // Sequential
                nextIndex = (_currentTrackIndex + 1) % musicTracks.Length;
            }

            PlayMusic(nextIndex);
        }

        /// <summary>
        /// Stop all music playback.
        /// </summary>
        public void StopMusic()
        {
            _isCrossfading = false;
            musicSourceA.Stop();
            musicSourceB.Stop();
        }

        #endregion

        #region Ambient

        /// <summary>
        /// Set ambient layer volume (for day/night transitions).
        /// </summary>
        public void SetAmbientDayNight(float dayBlend)
        {
            _dayAmbientVolume = Mathf.Lerp(0.5f, 1f, dayBlend);
            _nightAmbientVolume = Mathf.Lerp(0.8f, 0.3f, dayBlend);
        }

        private void UpdateAmbientVolumes()
        {
            foreach (var layer in ambientLayers)
            {
                if (layer.source == null) continue;

                float targetVolume = layer.baseVolume * ambientVolumeMultiplier * masterVolume;

                if (layer.source.isPlaying && Mathf.Abs(layer.source.volume - targetVolume) > 0.01f)
                {
                    layer.source.volume = Mathf.Lerp(layer.source.volume, targetVolume, Time.deltaTime * 2f);
                }
            }
        }

        /// <summary>
        /// Play an ambient layer by name.
        /// </summary>
        public void PlayAmbient(string layerName)
        {
            foreach (var layer in ambientLayers)
            {
                if (layer.layerName == layerName && layer.source != null && !layer.source.isPlaying)
                {
                    layer.source.Play();
                    return;
                }
            }
        }

        /// <summary>
        /// Stop an ambient layer by name.
        /// </summary>
        public void StopAmbient(string layerName)
        {
            foreach (var layer in ambientLayers)
            {
                if (layer.layerName == layerName && layer.source != null)
                {
                    layer.source.Stop();
                    return;
                }
            }
        }

        #endregion

        #region SFX

        /// <summary>
        /// Play a one-shot SFX from a named group.
        /// </summary>
        public void PlaySFX(string groupName)
        {
            PlaySFX(groupName, Vector3.zero);
        }

        /// <summary>
        /// Play SFX at a world position.
        /// </summary>
        public void PlaySFX(string groupName, Vector3 position)
        {
            if (!_sfxGroupMap.TryGetValue(groupName, out SFXGroup group))
            {
                Debug.LogWarning($"[AudioManager] SFX group '{groupName}' not found");
                return;
            }

            if (group.clips == null || group.clips.Length == 0) return;

            AudioClip clip = group.clips[Random.Range(0, group.clips.Length)];
            AudioSource source = GetSFXSource();

            if (source == null) return;

            source.transform.position = position;
            source.clip = clip;
            source.volume = group.baseVolume * sfxVolumeMultiplier * masterVolume;
            source.pitch = 1f + Random.Range(-group.pitchVariation, group.pitchVariation);
            source.Play();

            // Return to pool after clip ends
            StartCoroutine(ReturnToPool(source, clip.length + 0.1f));
        }

        private AudioSource GetSFXSource()
        {
            // Find inactive source or create new
            if (_sfxPool.Count > 0)
            {
                AudioSource source = _sfxPool.Dequeue();
                if (source != null)
                {
                    source.gameObject.SetActive(true);
                    return source;
                }
            }

            // Pool exhausted - reuse oldest active source
            if (sfxPoolParent != null)
            {
                for (int i = 0; i < sfxPoolParent.childCount; i++)
                {
                    AudioSource s = sfxPoolParent.GetChild(i).GetComponent<AudioSource>();
                    if (s != null && s.gameObject.activeSelf && !s.isPlaying)
                    {
                        return s;
                    }
                }
            }

            return null;
        }

        private void ReturnToPool(AudioSource source, float delay)
        {
            if (source == null) yield break;

            yield return new WaitForSeconds(delay);
            source.gameObject.SetActive(false);
            _sfxPool.Enqueue(source);
        }

        private System.Collections.IEnumerator ReturnToPool(AudioSource source, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (source != null)
            {
                source.gameObject.SetActive(false);
                _sfxPool.Enqueue(source);
            }
        }

        private void InitializeSFXPool()
        {
            _sfxPool = new Queue<AudioSource>();

            if (sfxPoolParent == null)
            {
                GameObject poolObj = new GameObject("SFXPool");
                poolObj.transform.SetParent(transform);
                sfxPoolParent = poolObj.transform;
            }

            for (int i = 0; i < maxSFXInstances; i++)
            {
                GameObject go = new GameObject($"SFX_{i}");
                go.transform.SetParent(sfxPoolParent);
                AudioSource source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.maxDistance = 30f;
                source.minDistance = 2f;
                go.SetActive(false);
                _sfxPool.Enqueue(source);
            }
        }

        private void InitializeGroupMap()
        {
            _sfxGroupMap = new Dictionary<string, SFXGroup>();
            foreach (var group in sfxGroups)
            {
                if (!_sfxGroupMap.ContainsKey(group.groupName))
                {
                    _sfxGroupMap.Add(group.groupName, group);
                }
            }
        }

        #endregion

        #region Volume Control

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
        }

        public void SetMusicVolume(float volume)
        {
            musicVolumeMultiplier = Mathf.Clamp01(volume);
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolumeMultiplier = Mathf.Clamp01(volume);
        }

        public void SetAmbientVolume(float volume)
        {
            ambientVolumeMultiplier = Mathf.Clamp01(volume);
        }

        #endregion

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
