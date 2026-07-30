using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Handles player interactions with objects in the world.
    /// Detects nearby interactables and manages interaction state.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float interactionRange = 2.5f;
        [SerializeField] private float interactionRadius = 0.5f;
        [SerializeField] private LayerMask interactableLayer = 1 << 6; // Layer 6 = Interactable
        [SerializeField] private Transform interactionPoint;

        [Header("Interaction Feedback")]
        [SerializeField] private float interactionCooldown = 0.3f;

        public Game.Interaction.InteractableObject CurrentTarget { get; private set; }
        public bool HasTarget => CurrentTarget != null;
        public bool IsInteracting { get; private set; }

        private PlayerController _playerController;
        private Camera _mainCamera;
        private float _lastInteractionTime;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController>();
            _mainCamera = Camera.main;

            if (interactionPoint == null)
                interactionPoint = transform;
        }

        private void Update()
        {
            if (IsInteracting)
                return;

            FindNearestInteractable();

            if (_playerController.InteractPressed && HasTarget && CanInteract())
            {
                StartInteraction();
            }
        }

        private void FindNearestInteractable()
        {
            Vector3 origin = interactionPoint.position;
            Collider[] colliders = Physics.OverlapSphere(origin, interactionRange, interactableLayer);

            InteractableObject nearest = null;
            float nearestDist = float.MaxValue;

            foreach (Collider col in colliders)
            {
                if (col.TryGetComponent<Game.Interaction.InteractableObject>(out var interactable))
                {
                    if (!interactable.CanInteract) continue;

                    float dist = Vector3.Distance(origin, col.transform.position);
                    if (dist < nearestDist)
                    {
                        nearestDist = dist;
                        nearest = interactable;
                    }
                }
            }

            if (CurrentTarget != nearest)
            {
                if (CurrentTarget != null)
                    CurrentTarget.OnPlayerExitRange();

                CurrentTarget = nearest;

                if (CurrentTarget != null)
                    CurrentTarget.OnPlayerEnterRange();
            }
        }

        private bool CanInteract()
        {
            return Time.time >= _lastInteractionTime + interactionCooldown;
        }

        private void StartInteraction()
        {
            IsInteracting = true;
            _lastInteractionTime = Time.time;
            _playerController.InteractPressed = false;

            CurrentTarget.Interact(gameObject);

            // Reset interaction state after a short delay
            Invoke(nameof(EndInteraction), 0.5f);
        }

        private void EndInteraction()
        {
            IsInteracting = false;
        }

        public void ForceInteract(Game.Interaction.InteractableObject target)
        {
            if (target == null || !target.CanInteract) return;

            CurrentTarget = target;
            StartInteraction();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.3f);
            Vector3 origin = interactionPoint != null ? interactionPoint.position : transform.position;
            Gizmos.DrawWireSphere(origin, interactionRange);
        }
    }
}
