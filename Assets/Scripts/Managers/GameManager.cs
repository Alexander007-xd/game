using UnityEngine;
using Game.Player;
using Game.CameraSystem;
using Game.UI;
using Game.World;
using Game.Interaction;
using Game.Audio;
using Game.Optimization;

namespace Game.Managers
{
    /// <summary>
    /// Central game manager that initializes and orchestrates all game systems.
    /// Handles game state, spawning, and system coordination.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [System.Serializable]
        public class GameSettings
        {
            public bool startWithTutorial = false;
            public bool autoSpawnPlayer = true;
            public Vector3 spawnPosition = Vector3.zero;
            public float startTimeOfDay = 0.25f; // Dawn
            public bool progressTimeAutomatically = true;
        }

        [Header("Game Settings")]
        [SerializeField] private GameSettings gameSettings;

        [Header("Core References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;
        [SerializeField] private UIController uiController;
        [SerializeField] private DayNightCycle dayNightCycle;
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField] private AudioManager audioManager;
        [SerializeField] private PerformanceManager performanceManager;

        [Header("Player Prefab")]
        [SerializeField] private GameObject playerPrefab;

        [Header("Environment")]
        [SerializeField] private Transform environmentContainer;

        // Public state
        public static GameManager Instance { get; private set; }
        public GameState CurrentState { get; private set; }
        public int CollectibleCount { get; private set; }
        public int TotalCollectibles { get; private set; }

        // Events
        public System.Action<GameState> OnGameStateChanged;
        public System.Action<int, int> OnCollectibleUpdated;

        // Internal
        private GameObject _playerInstance;
        private bool _initialized;

        public enum GameState
        {
            Loading,
            Playing,
            Paused,
            Menu
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            CurrentState = GameState.Loading;
        }

        private void Start()
        {
            InitializeGame();
        }

        private async void InitializeGame()
        {
            Debug.Log("[GameManager] Initializing game...");

            // 1. Show loading screen
            if (uiController != null)
                uiController.ShowLoadingScreen();

            // 2. Initialize performance manager
            if (performanceManager == null)
                performanceManager = FindObjectOfType<PerformanceManager>();

            // 3. Generate or setup world
            if (worldGenerator != null)
            {
                worldGenerator.GenerateWorld();
            }

            // 4. Spawn player
            if (gameSettings.autoSpawnPlayer && playerPrefab != null)
            {
                SpawnPlayer();
            }

            // 5. Initialize day/night cycle
            if (dayNightCycle != null)
            {
                dayNightCycle.SetTime(gameSettings.startTimeOfDay);
                dayNightCycle.autoProgress = gameSettings.progressTimeAutomatically;
                dayNightCycle.OnDayNightTransition += OnDayNightTransition;
            }

            // 6. Setup UI
            SetupUI();

            // 7. Setup collectible tracking
            SetupCollectibles();

            // 8. Start audio
            if (audioManager == null)
                audioManager = FindObjectOfType<AudioManager>();

            // 9. Finalize
            _initialized = true;
            SetGameState(GameState.Playing);

            // 10. Hide loading screen
            if (uiController != null)
                uiController.HideLoadingScreen();

            // 11. Welcome notification
            if (uiController != null)
                uiController.ShowNotification("Welcome to the Dreaming Fields");

            Debug.Log("[GameManager] Game initialization complete");
        }

        private void SpawnPlayer()
        {
            Vector3 spawnPos = gameSettings.spawnPosition;

            // Use world generator's spawn point if available
            if (worldGenerator != null && worldGenerator.PlayerSpawnPosition != Vector3.zero)
            {
                spawnPos = worldGenerator.PlayerSpawnPosition;
            }

            // Instantiate player
            if (playerPrefab != null)
            {
                _playerInstance = Instantiate(playerPrefab, spawnPos, Quaternion.identity);

                // Get references
                playerController = _playerInstance.GetComponent<PlayerController>();
                PlayerInteraction playerInteraction = _playerInstance.GetComponent<PlayerInteraction>();
                PlayerAnimator playerAnimator = _playerInstance.GetComponent<PlayerAnimator>();

                if (playerController == null)
                    playerController = _playerInstance.AddComponent<PlayerController>();
            }

            // Setup camera
            if (thirdPersonCamera != null)
            {
                if (_playerInstance != null)
                {
                    var camComponent = thirdPersonCamera.GetComponent<ThirdPersonCamera>();
                    if (camComponent != null)
                    {
                        // Camera will auto-find player via tag
                    }
                    else
                    {
                        thirdPersonCamera.gameObject.AddComponent<ThirdPersonCamera>();
                    }
                }
            }
        }

        private void SetupUI()
        {
            if (uiController == null) return;

            // Connect joystick to player
            if (uiController.MovementJoystick != null && playerController != null)
            {
                uiController.MovementJoystick.OnJoystickMoved += (dir) =>
                {
                    if (playerController != null)
                        playerController.MoveInput = dir;
                };

                uiController.MovementJoystick.OnJoystickReleased += () =>
                {
                    if (playerController != null)
                        playerController.MoveInput = Vector2.zero;
                };
            }

            // Connect jump button
            if (uiController.JumpButton != null && playerController != null)
            {
                uiController.JumpButton.OnButtonClicked += (id) =>
                {
                    if (playerController != null)
                        playerController.JumpPressed = true;
                };
            }

            // Connect run button
            if (uiController.RunButton != null && playerController != null)
            {
                uiController.RunButton.OnButtonPressed += (id) =>
                {
                    if (playerController != null)
                        playerController.IsRunning = true;
                };
                uiController.RunButton.OnButtonReleased += (id) =>
                {
                    if (playerController != null)
                        playerController.IsRunning = false;
                };
            }

            // Connect interact button
            if (uiController.InteractButton != null && playerController != null)
            {
                uiController.InteractButton.OnButtonClicked += (id) =>
                {
                    if (playerController != null)
                        playerController.InteractPressed = true;
                };
            }

            // Collectible callbacks
            Collectible.OnAnyCollected += OnCollectibleCollected;
        }

        private void SetupCollectibles()
        {
            var collectibles = FindObjectsOfType<Collectible>();
            TotalCollectibles = collectibles.Length;
            CollectibleCount = 0;

            if (uiController != null)
            {
                uiController.UpdateCollectibleCount(0, TotalCollectibles);
            }
        }

        private void OnCollectibleCollected(Collectible collectible)
        {
            CollectibleCount++;

            if (uiController != null)
            {
                uiController.UpdateCollectibleCount(CollectibleCount, TotalCollectibles);
                uiController.ShowNotification($"Collected {collectible.ObjectName}! +{collectible.Value}");
                uiController.ExpandCrosshair();
            }

            OnCollectibleUpdated?.Invoke(CollectibleCount, TotalCollectibles);

            Debug.Log($"[GameManager] Collected {collectible.ObjectName} ({CollectibleCount}/{TotalCollectibles})");
        }

        private void OnDayNightTransition(bool isDay)
        {
            if (uiController != null)
            {
                string message = isDay ? "Morning light fills the valley..." : "Stars begin to appear...";
                uiController.ShowNotification(message, 2.5f);
            }
        }

        private void Update()
        {
            if (!_initialized || CurrentState != GameState.Playing) return;

            // Pass player speed to camera for shake
            if (thirdPersonCamera != null && playerController != null)
            {
                var camScript = thirdPersonCamera.GetComponent<ThirdPersonCamera>();
                if (camScript != null)
                {
                    camScript.CurrentSpeed = playerController.CurrentSpeed;
                }
            }

            // Handle pause (back button on Android)
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
        }

        public void SetGameState(GameState newState)
        {
            GameState previousState = CurrentState;
            CurrentState = newState;

            OnGameStateChanged?.Invoke(newState);

            Debug.Log($"[GameManager] State: {previousState} -> {newState}");
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetGameState(GameState.Paused);
                if (uiController != null)
                    uiController.TogglePauseMenu(true);
                Time.timeScale = 0f;
            }
            else if (CurrentState == GameState.Paused)
            {
                SetGameState(GameState.Playing);
                if (uiController != null)
                    uiController.TogglePauseMenu(false);
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// Teleport player to a world position (for debug/testing).
        /// </summary>
        public void TeleportPlayer(Vector3 position)
        {
            if (playerController != null)
            {
                playerController.TeleportTo(position);
                if (thirdPersonCamera != null)
                {
                    var cam = thirdPersonCamera.GetComponent<ThirdPersonCamera>();
                    if (cam != null) cam.SnapToTarget();
                }
            }
        }

        /// <summary>
        /// Reset the entire game state.
        /// </summary>
        public void ResetGame()
        {
            CollectibleCount = 0;
            if (uiController != null)
                uiController.UpdateCollectibleCount(0, TotalCollectibles);

            if (playerController != null)
                playerController.TeleportTo(gameSettings.spawnPosition);

            if (thirdPersonCamera != null)
            {
                var cam = thirdPersonCamera.GetComponent<ThirdPersonCamera>();
                if (cam != null) cam.ResetView();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            Collectible.OnAnyCollected -= OnCollectibleCollected;

            if (dayNightCycle != null)
                dayNightCycle.OnDayNightTransition -= OnDayNightTransition;
        }
    }
}
