using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Mobile virtual joystick with smooth response, dead zone,
    /// visual feedback, and multi-touch support.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Visual")]
        [SerializeField] private RectTransform joystickArea;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float handleRadius = 80f;
        [SerializeField] private float knobReturnSpeed = 10f;

        [Header("Input")]
        [SerializeField] private float deadZone = 0.1f;
        [SerializeField] private AnimationCurve responseCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Customization")]
        [SerializeField] private Color activeColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] private bool hideOnRelease = false;

        // Output
        public Vector2 Direction { get; private set; }
        public float Magnitude { get; private set; }
        public bool IsPressed { get; private set; }

        // Callback events
        public System.Action<Vector2> OnJoystickMoved;
        public System.Action OnJoystickReleased;

        private Image _joystickImage;
        private Image _knobImage;
        private CanvasGroup _canvasGroup;
        private Vector2 _joystickCenter;
        private int _pointerId = -1;
        private Vector2 _inputVector;

        private void Awake()
        {
            if (joystickArea == null)
                joystickArea = GetComponent<RectTransform>();
            if (knob == null)
                knob = transform.Find("Knob") as RectTransform;

            _joystickImage = joystickArea.GetComponent<Image>();
            _knobImage = knob?.GetComponent<Image>();
            _canvasGroup = GetComponent<CanvasGroup>();

            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _joystickCenter = joystickArea.position;
            Direction = Vector2.zero;
            Magnitude = 0f;

            SetVisualState(false);
        }

        private void OnEnable()
        {
            // Reset state
            Direction = Vector2.zero;
            Magnitude = 0f;
            IsPressed = false;
            _pointerId = -1;

            if (knob != null)
                knob.anchoredPosition = Vector2.zero;

            SetVisualState(false);
        }

        private void Update()
        {
            // Smoothly return knob when released
            if (!IsPressed)
            {
                if (knob != null && knob.anchoredPosition.magnitude > 0.01f)
                {
                    knob.anchoredPosition = Vector2.Lerp(
                        knob.anchoredPosition, Vector2.zero,
                        Time.unscaledDeltaTime * knobReturnSpeed);

                    _joystickCenter = joystickArea.position;
                }

                if (knob != null && knob.anchoredPosition.magnitude <= 0.01f)
                {
                    knob.anchoredPosition = Vector2.zero;
                }

                Direction = Vector2.zero;
                Magnitude = 0f;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != -1) return; // Already tracking a touch

            _pointerId = eventData.pointerId;
            _joystickCenter = joystickArea.position;
            IsPressed = true;

            SetVisualState(true);
            ProcessDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            ProcessDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;

            ResetJoystick();
            OnJoystickReleased?.Invoke();
        }

        private void ProcessDrag(PointerEventData eventData)
        {
            Vector2 dragPos = eventData.position;
            Vector2 delta = dragPos - _joystickCenter;

            float distance = Mathf.Clamp(delta.magnitude, 0f, handleRadius);
            Vector2 direction = distance > 0.001f ? delta / delta.magnitude : Vector2.zero;

            // Apply dead zone
            float normalizedMagnitude = distance / handleRadius;
            if (normalizedMagnitude < deadZone)
            {
                normalizedMagnitude = 0f;
                direction = Vector2.zero;
            }
            else
            {
                // Remap 0-1 accounting for dead zone
                normalizedMagnitude = (normalizedMagnitude - deadZone) / (1f - deadZone);
            }

            // Apply response curve
            float curvedMagnitude = responseCurve.Evaluate(normalizedMagnitude);

            _inputVector = direction * curvedMagnitude;
            Direction = _inputVector;
            Magnitude = curvedMagnitude;

            // Move knob visual
            if (knob != null)
            {
                knob.anchoredPosition = direction * distance;
            }

            OnJoystickMoved?.Invoke(_inputVector);
        }

        private void ResetJoystick()
        {
            _pointerId = -1;
            IsPressed = false;
            Direction = Vector2.zero;
            Magnitude = 0f;
            _inputVector = Vector2.zero;

            SetVisualState(false);

            if (knob != null)
                knob.anchoredPosition = Vector2.zero;
        }

        private void SetVisualState(bool active)
        {
            if (_joystickImage != null)
                _joystickImage.color = active ? activeColor : inactiveColor;

            if (_knobImage != null)
                _knobImage.color = active ? activeColor : inactiveColor;

            if (hideOnRelease && _canvasGroup != null)
            {
                _canvasGroup.alpha = active ? 1f : 0.4f;
            }
        }
    }
}
