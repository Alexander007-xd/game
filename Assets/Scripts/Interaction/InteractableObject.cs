using UnityEngine;
using UnityEngine.Events;

namespace Game.Interaction
{
    /// <summary>
    /// Base component for any interactable object in the world.
    /// Supports interaction events, range detection, and visual feedback.
    /// </summary>
    public class InteractableObject : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private string objectName = "Object";
        [SerializeField] private string interactionPrompt = "Interact";
        [SerializeField] private bool autoInteract = false;
        [SerializeField] private bool oneTimeInteraction = false;
        [SerializeField] private float interactionDelay = 0f;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject highlightEffect;
        [SerializeField] private Color highlightColor = new Color(0.4f, 0.8f, 1f, 0.3f);
        [SerializeField] private bool useOutline = true;

        [Header("Events")]
        [SerializeField] private UnityEvent OnInteracted;
        [SerializeField] private UnityEvent OnPlayerEnterRangeEvent;
        [SerializeField] private UnityEvent OnPlayerExitRangeEvent;

        // Public state
        public string ObjectName => objectName;
        public string InteractionPrompt => interactionPrompt;
        public bool CanInteract { get; protected set; } = true;
        public bool HasBeenInteracted { get; private set; }
        public bool PlayerInRange { get; private set; }

        // Components
        protected Collider _collider;
        protected Renderer[] _renderers;
        protected MaterialPropertyBlock _propBlock;
        protected Transform _playerTransform;

        // Events for UI
        public System.Action<InteractableObject> OnInteractionStart;
        public System.Action<InteractableObject> OnInteractionComplete;

        protected virtual void Awake()
        {
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
            _propBlock = new MaterialPropertyBlock();

            if (highlightEffect != null)
                highlightEffect.SetActive(false);
        }

        protected virtual void OnEnable()
        {
            // Reset state for one-time interactions when re-enabled
            if (!oneTimeInteraction)
            {
                HasBeenInteracted = false;
                CanInteract = true;
            }
        }

        protected virtual void Update()
        {
            UpdateHighlight();
        }

        public virtual void Interact(GameObject interactor)
        {
            if (!CanInteract || (oneTimeInteraction && HasBeenInteracted))
                return;

            HasBeenInteracted = true;

            OnInteractionStart?.Invoke(this);

            if (interactionDelay > 0f)
            {
                Invoke(nameof(ExecuteInteraction), interactionDelay);
            }
            else
            {
                ExecuteInteraction();
            }

            if (oneTimeInteraction)
                CanInteract = false;
        }

        protected virtual void ExecuteInteraction()
        {
            OnInteracted?.Invoke();
            OnInteractionComplete?.Invoke(this);
        }

        public virtual void OnPlayerEnterRange()
        {
            PlayerInRange = true;
            OnPlayerEnterRangeEvent?.Invoke();
        }

        public virtual void OnPlayerExitRange()
        {
            PlayerInRange = false;
            OnPlayerExitRangeEvent?.Invoke();
        }

        protected virtual void UpdateHighlight()
        {
            // Visual feedback when player is in range
            bool showHighlight = PlayerInRange && CanInteract;

            if (highlightEffect != null)
                highlightEffect.SetActive(showHighlight);

            if (useOutline && _renderers != null)
            {
                foreach (var renderer in _renderers)
                {
                    renderer.GetPropertyBlock(_propBlock);
                    // Toggle emission/outline via shader property
                    _propBlock.SetFloat("_Highlight", showHighlight ? 1f : 0f);
                    renderer.SetPropertyBlock(_propBlock);
                }
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            // Show interaction range
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, 2f);
        }
    }
}
