using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Manages player animation states and crossfades for smooth transitions.
    /// Works with the PlayerController to drive blend trees and animation parameters.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class PlayerAnimator : MonoBehaviour
    {
        [Header("Animation Settings")]
        [SerializeField] private float idleBreathIntensity = 0.02f;
        [SerializeField] private float idleBreathSpeed = 1.5f;
        [SerializeField] private float animationTransitionTime = 0.15f;

        // Animation parameter hashes
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsRunningHash = Animator.StringToHash("IsRunning");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int JumpTriggerHash = Animator.StringToHash("Jump");
        private static readonly int LandTriggerHash = Animator.StringToHash("Land");
        private static readonly int InteractTriggerHash = Animator.StringToHash("Interact");

        private Animator _animator;
        private PlayerController _playerController;
        private Vector3 _idleBreathOffset;
        private float _idleBreathTimer;

        // Idle breath (subtle bobbing) offsets for non-animated bones
        public Vector3 IdleBreathOffset => _idleBreathOffset;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _playerController = GetComponent<PlayerController>();

            // Set animator update mode to Normal for smoothness on mobile
            _animator.updateMode = AnimatorUpdateMode.Normal;
        }

        private void Update()
        {
            if (_animator == null || !_animator.isActiveAndEnabled)
                return;

            // Idle breathing animation (subtle)
            _idleBreathTimer += Time.deltaTime * idleBreathSpeed;
            _idleBreathOffset = new Vector3(
                0f,
                Mathf.Sin(_idleBreathTimer) * idleBreathIntensity,
                0f
            );
        }

        public void TriggerJump()
        {
            if (_animator != null)
                _animator.SetTrigger(JumpTriggerHash);
        }

        public void TriggerLand()
        {
            if (_animator != null)
                _animator.SetTrigger(LandTriggerHash);
        }

        public void TriggerInteract()
        {
            if (_animator != null)
                _animator.SetTrigger(InteractTriggerHash);
        }

        /// <summary>
        /// Plays a one-shot animation clip by name with crossfade.
        /// </summary>
        public void PlayOneShot(string clipName, float transitionTime = 0.1f)
        {
            if (_animator != null)
                _animator.CrossFadeInFixedTime(clipName, transitionTime);
        }

        /// <summary>
        /// Sets a custom float parameter on the animator.
        /// </summary>
        public void SetFloat(int hash, float value)
        {
            if (_animator != null)
                _animator.SetFloat(hash, value, animationTransitionTime, Time.deltaTime);
        }

        // Animation event callbacks (called from animation clips)
        public void OnFootstepLeft()
        {
            // Communicated via PlayerController's footstep system
        }

        public void OnFootstepRight()
        {
            // Communicated via PlayerController's footstep system
        }

        public void OnInteractionComplete()
        {
            // Animation event signals interaction animation ended
        }
    }
}
