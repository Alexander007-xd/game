using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Mobile action button (jump, interact, etc.) with smooth press/release
    /// feedback, cooldown visualization, and anime-style appearance.
    /// </summary>
    public class ActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Button Settings")]
        [SerializeField] private string buttonId = "action";
        [SerializeField] private bool isToggle = false;
        [SerializeField] private float cooldownDuration = 0f;

        [Header("Visual")]
        [SerializeField] private Image buttonImage;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private Image glowImage;
        [SerializeField] private float pressScale = 0.85f;
        [SerializeField] private float scaleReturnSpeed = 8f;

        [Header("Feedback")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color pressedColor = new Color(0.8f, 0.9f, 1f);
        [SerializeField] private Color cooldownColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);

        // Events
        public System.Action<string> OnButtonPressed;
        public System.Action<string> OnButtonReleased;
        public System.Action<string> OnButtonClicked;

        // State
        public bool IsPressed { get; private set; }
        public bool IsOnCooldown { get; private set; }
        public string ButtonId => buttonId;

        private RectTransform _rectTransform;
        private Vector3 _originalScale;
        private float _cooldownTimer;
        private bool _toggledOn;
        private Image _mainImage;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _originalScale = _rectTransform != null ? _rectTransform.localScale : Vector3.one;
            _mainImage = buttonImage != null ? buttonImage : GetComponent<Image>();

            if (glowImage != null)
                glowImage.gameObject.SetActive(false);

            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount = 0f;
        }

        private void Update()
        {
            // Handle cooldown timer
            if (IsOnCooldown)
            {
                _cooldownTimer -= Time.unscaledDeltaTime;
                if (cooldownOverlay != null)
                    cooldownOverlay.fillAmount = _cooldownTimer / cooldownDuration;

                if (_cooldownTimer <= 0f)
                {
                    IsOnCooldown = false;
                    if (cooldownOverlay != null)
                        cooldownOverlay.fillAmount = 0f;
                    SetButtonColor(normalColor);
                }
            }

            // Scale return
            if (_rectTransform != null && !IsPressed)
            {
                _rectTransform.localScale = Vector3.Lerp(
                    _rectTransform.localScale, _originalScale,
                    Time.unscaledDeltaTime * scaleReturnSpeed);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsOnCooldown && !isToggle) return;

            IsPressed = true;

            // Scale effect
            if (_rectTransform != null)
                _rectTransform.localScale = _originalScale * pressScale;

            SetButtonColor(pressedColor);

            // Show glow
            if (glowImage != null)
                glowImage.gameObject.SetActive(true);

            OnButtonPressed?.Invoke(buttonId);

            // For non-toggle buttons, trigger click on press
            if (!isToggle)
            {
                OnButtonClicked?.Invoke(buttonId);
                StartCooldown();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsPressed) return;

            IsPressed = false;

            // Scale return
            if (_rectTransform != null)
                _rectTransform.localScale = _originalScale;

            SetButtonColor(normalColor);

            // Hide glow
            if (glowImage != null)
                glowImage.gameObject.SetActive(false);

            OnButtonReleased?.Invoke(buttonId);

            // For toggle buttons, trigger on release
            if (isToggle)
            {
                _toggledOn = !_toggledOn;
                OnButtonClicked?.Invoke(buttonId);

                // Visual feedback for toggled state
                if (_toggledOn)
                    SetButtonColor(new Color(0.7f, 0.85f, 1f));
                else
                    SetButtonColor(normalColor);
            }
        }

        private void StartCooldown()
        {
            if (cooldownDuration <= 0f) return;

            IsOnCooldown = true;
            _cooldownTimer = cooldownDuration;
            SetButtonColor(cooldownColor);

            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount = 1f;
        }

        private void SetButtonColor(Color color)
        {
            if (_mainImage != null)
                _mainImage.color = color;
        }

        /// <summary>
        /// Force reset the button to its normal state.
        /// </summary>
        public void ResetButton()
        {
            IsPressed = false;
            IsOnCooldown = false;
            _cooldownTimer = 0f;
            _toggledOn = false;

            if (_rectTransform != null)
                _rectTransform.localScale = _originalScale;

            SetButtonColor(normalColor);

            if (cooldownOverlay != null)
                cooldownOverlay.fillAmount = 0f;

            if (glowImage != null)
                glowImage.gameObject.SetActive(false);
        }
    }
}
