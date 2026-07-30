using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game.UI
{
    /// <summary>
    /// Main UI controller managing all on-screen elements: joystick, action buttons,
    /// HUD, menus, and transitions. Designed for mobile with anime-style aesthetic.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        [System.Serializable]
        public class HUDGroup
        {
            public CanvasGroup group;
            public bool startVisible = true;
        }

        [System.Serializable]
        public class CollectibleDisplay
        {
            public TextMeshProUGUI countText;
            public Image icon;
            public Animator animator;
        }

        [Header("Joystick")]
        [SerializeField] private VirtualJoystick movementJoystick;

        [Header("Action Buttons")]
        [SerializeField] private ActionButton jumpButton;
        [SerializeField] private ActionButton interactButton;
        [SerializeField] private ActionButton runButton;

        [Header("HUD")]
        [SerializeField] private HUDGroup gameplayHUD;
        [SerializeField] private HUDGroup loadingScreen;
        [SerializeField] private HUDGroup pauseMenu;
        [SerializeField] private HUDGroup settingsPanel;

        [Header("Collectibles")]
        [SerializeField] private CollectibleDisplay collectibleDisplay;
        [SerializeField] private GameObject collectiblePopup;

        [Header("Interaction Prompt")]
        [SerializeField] private CanvasGroup interactionPrompt;
        [SerializeField] private TextMeshProUGUI interactionText;
        [SerializeField] private float promptFadeSpeed = 4f;

        [Header("Notifications")]
        [SerializeField] private TextMeshProUGUI notificationText;
        [SerializeField] private float notificationDuration = 2f;

        [Header("Crosshair")]
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private float crosshairExpandSpeed = 4f;
        [SerializeField] private float crosshairMaxSize = 1.5f;

        [Header("Smooth Transitions")]
        [SerializeField] private float fadeSpeed = 3f;

        // Public accessors
        public VirtualJoystick MovementJoystick => movementJoystick;
        public ActionButton JumpButton => jumpButton;
        public ActionButton InteractButton => interactButton;
        public ActionButton RunButton => runButton;

        // Player state callbacks (set by GameManager)
        public System.Action<bool> OnRunToggled;

        // Internal state
        private float _currentFadeAlpha;
        private bool _isLoading;
        private float _notificationTimer;
        private float _promptAlpha;
        private Camera _mainCamera;

        private void Awake()
        {
            _mainCamera = Camera.main;
            _currentFadeAlpha = 1f;

            // Initialize HUD states
            ApplyGroupAlpha(gameplayHUD, gameplayHUD.startVisible ? 1f : 0f);
            ApplyGroupAlpha(loadingScreen, loadingScreen.startVisible ? 1f : 0f);
            ApplyGroupAlpha(pauseMenu, 0f);
            ApplyGroupAlpha(settingsPanel, 0f);

            if (interactionPrompt != null)
                interactionPrompt.alpha = 0f;

            if (collectiblePopup != null)
                collectiblePopup.SetActive(false);

            SetupButtonCallbacks();
        }

        private void SetupButtonCallbacks()
        {
            if (runButton != null)
            {
                runButton.OnButtonPressed += (id) => OnRunToggled?.Invoke(true);
                runButton.OnButtonReleased += (id) => OnRunToggled?.Invoke(false);
            }
        }

        private void Update()
        {
            UpdateInteractionPrompt();
            UpdateNotifications();
            UpdateCrosshair();
        }

        #region Interaction Prompt

        private InteractablePromptTarget _currentPrompt;

        public void ShowInteractionPrompt(string text, InteractablePromptTarget target = null)
        {
            _currentPrompt = target;
            _promptAlpha = 1f;

            if (interactionText != null)
                interactionText.text = text;
        }

        public void HideInteractionPrompt()
        {
            _currentPrompt = null;
        }

        private void UpdateInteractionPrompt()
        {
            float targetAlpha = _currentPrompt != null ? 1f : 0f;
            _promptAlpha = Mathf.Lerp(_promptAlpha, targetAlpha, Time.deltaTime * promptFadeSpeed);

            if (interactionPrompt != null)
                interactionPrompt.alpha = _promptAlpha;

            // Position prompt above target in world space
            if (_currentPrompt != null && interactionPrompt != null && _currentPrompt.Target != null)
            {
                Vector3 worldPos = _currentPrompt.Target.position + Vector3.up * _currentPrompt.HeightOffset;
                Vector3 screenPos = _mainCamera != null
                    ? _mainCamera.WorldToScreenPoint(worldPos)
                    : worldPos;

                interactionPrompt.transform.position = screenPos;
            }
        }

        #endregion

        #region Notifications

        public void ShowNotification(string text, float duration = 2f)
        {
            if (notificationText != null)
            {
                notificationText.text = text;
                notificationText.canvasRenderer.SetAlpha(1f);
                _notificationTimer = duration;
            }
        }

        private void UpdateNotifications()
        {
            if (_notificationTimer <= 0f || notificationText == null) return;

            _notificationTimer -= Time.deltaTime;
            if (_notificationTimer <= 0f)
            {
                notificationText.CrossFadeAlpha(0f, 0.5f, true);
            }
        }

        #endregion

        #region Crosshair

        private float _crosshairTargetSize = 1f;

        private void UpdateCrosshair()
        {
            if (crosshair == null) return;

            float currentSize = crosshair.localScale.x;
            float newSize = Mathf.Lerp(currentSize, _crosshairTargetSize,
                Time.deltaTime * crosshairExpandSpeed);
            crosshair.localScale = Vector3.one * newSize;
        }

        public void ExpandCrosshair(float amount = 1.3f)
        {
            _crosshairTargetSize = crosshairMaxSize;
            Invoke(nameof(ResetCrosshair), 0.2f);
        }

        private void ResetCrosshair()
        {
            _crosshairTargetSize = 1f;
        }

        #endregion

        #region Screen Transitions

        public void ShowLoadingScreen()
        {
            _isLoading = true;
            ApplyGroupAlpha(loadingScreen, 1f);
            gameplayHUD.group.interactable = false;
        }

        public void HideLoadingScreen()
        {
            _isLoading = false;
            gameplayHUD.group.interactable = true;
            StartCoroutine(FadeGroupCoroutine(loadingScreen, 0f));
        }

        public void TogglePauseMenu(bool show)
        {
            ApplyGroupAlpha(pauseMenu, show ? 1f : 0f);
            gameplayHUD.group.interactable = !show;
            Time.timeScale = show ? 0f : 1f;
        }

        #endregion

        #region Collectible Display

        public void UpdateCollectibleCount(int current, int total)
        {
            if (collectibleDisplay?.countText != null)
                collectibleDisplay.countText.text = $"{current}/{total}";

            if (collectibleDisplay?.animator != null)
                collectibleDisplay.animator.SetTrigger("Pulse");

            if (collectiblePopup != null)
            {
                collectiblePopup.SetActive(true);
                CancelInvoke(nameof(HideCollectiblePopup));
                Invoke(nameof(HideCollectiblePopup), 1.5f);
            }
        }

        private void HideCollectiblePopup()
        {
            if (collectiblePopup != null)
                collectiblePopup.SetActive(false);
        }

        #endregion

        #region Helpers

        private void ApplyGroupAlpha(HUDGroup group, float alpha)
        {
            if (group?.group == null) return;
            group.group.alpha = alpha;
            group.group.interactable = alpha > 0.5f;
            group.group.blocksRaycasts = alpha > 0.5f;
        }

        private System.Collections.IEnumerator FadeGroupCoroutine(HUDGroup group, float targetAlpha)
        {
            if (group?.group == null) yield break;

            float startAlpha = group.group.alpha;
            float elapsed = 0f;

            while (elapsed < 1f)
            {
                elapsed += Time.deltaTime * fadeSpeed;
                group.group.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed);
                yield return null;
            }

            ApplyGroupAlpha(group, targetAlpha);
        }

        #endregion
    }

    /// <summary>
    /// Simple target reference for world-space UI prompts.
    /// </summary>
    [System.Serializable]
    public class InteractablePromptTarget
    {
        public Transform Target;
        public float HeightOffset = 2f;
    }
}
