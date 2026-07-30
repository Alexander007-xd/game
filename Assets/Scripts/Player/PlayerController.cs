using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Core player controller handling movement, physics, and state management.
    /// Designed for mobile with smooth acceleration/deceleration and joystick input.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float runSpeed = 7f;
        [SerializeField] private float acceleration = 8f;
        [SerializeField] private float deceleration = 10f;
        [SerializeField] private float airControl = 0.3f;
        [SerializeField] private float rotationSmoothTime = 0.08f;
        [SerializeField] private float jumpHeight = 1.5f;

        [Header("Gravity")]
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundCheckDistance = 0.15f;
        [SerializeField] private LayerMask groundLayer = -1;

        [Header("Audio")]
        [SerializeField] private AudioSource footstepSource;
        [SerializeField] private float footstepIntervalWalk = 0.5f;
        [SerializeField] private float footstepIntervalRun = 0.35f;

        // Public state
        public Vector2 MoveInput { get; set; }
        public bool IsRunning { get; set; }
        public bool JumpPressed { get; set; }
        public bool InteractPressed { get; set; }
        public bool IsGrounded { get; private set; }
        public Vector3 Velocity => _velocity;
        public float CurrentSpeed { get; private set; }
        public float SpeedNormalized => CurrentSpeed / runSpeed;

        // Components
        private CharacterController _controller;
        private Animator _animator;
        private Vector3 _velocity;
        private float _verticalVelocity;
        private float _rotationVelocity;
        private float _footstepTimer;
        private bool _wasGrounded;
        private Vector3 _lastMoveDirection;

        // Camera-relative movement
        private Transform _cameraTransform;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _animator = GetComponent<Animator>();
            _cameraTransform = Camera.main?.transform;
        }

        private void OnEnable()
        {
            _velocity = Vector3.zero;
            _verticalVelocity = 0f;
            _footstepTimer = 0f;
        }

        private void Update()
        {
            HandleGroundCheck();
            HandleMovement();
            HandleGravity();
            HandleJump();
            HandleRotation();
            ApplyMovement();
            UpdateAnimator();
            HandleFootsteps();
        }

        private void HandleGroundCheck()
        {
            bool wasGrounded = IsGrounded;
            IsGrounded = _controller.isGrounded;

            // Extra ground check for slopes
            if (!IsGrounded)
            {
                Vector3 origin = transform.position + Vector3.up * 0.1f;
                IsGrounded = Physics.SphereCast(origin, _controller.radius, Vector3.down, out RaycastHit hit,
                    groundCheckDistance + 0.1f, groundLayer);

                if (IsGrounded && _verticalVelocity < 0)
                {
                    _verticalVelocity = -2f;
                }
            }

            // Landed this frame
            if (IsGrounded && !wasGrounded && _verticalVelocity < -1f)
            {
                OnLanded();
            }

            _wasGrounded = wasGrounded;
        }

        private void HandleMovement()
        {
            Vector3 moveDirection = Vector3.zero;

            if (_cameraTransform != null)
            {
                // Camera-relative movement
                Vector3 forward = _cameraTransform.forward;
                Vector3 right = _cameraTransform.right;
                forward.y = 0f;
                right.y = 0f;
                forward.Normalize();
                right.Normalize();

                moveDirection = (forward * MoveInput.y + right * MoveInput.x);
            }
            else
            {
                moveDirection = new Vector3(MoveInput.x, 0f, MoveInput.y);
            }

            if (moveDirection.magnitude > 1f)
                moveDirection.Normalize();

            // Target speed
            float targetSpeed = IsRunning ? runSpeed : walkSpeed;
            targetSpeed *= moveDirection.magnitude;

            // Smooth acceleration/deceleration
            float accelerationRate = moveDirection.magnitude > 0.1f ? acceleration : deceleration;
            float speedFactor = IsGrounded ? 1f : airControl;

            CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetSpeed * speedFactor,
                accelerationRate * Time.deltaTime * speedFactor);

            Vector3 targetVelocity = moveDirection * CurrentSpeed;
            targetVelocity.y = 0f;

            // Blend with current horizontal velocity for smoothness
            _velocity = Vector3.Lerp(_velocity, targetVelocity, acceleration * Time.deltaTime);

            if (moveDirection.magnitude > 0.1f)
            {
                _lastMoveDirection = moveDirection;
            }
        }

        private void HandleGravity()
        {
            if (IsGrounded && _verticalVelocity < 0)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;
            _velocity.y = _verticalVelocity;
        }

        private void HandleJump()
        {
            if (JumpPressed && IsGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                JumpPressed = false;
                IsGrounded = false;
                OnJumped();
            }
        }

        private void HandleRotation()
        {
            Vector3 moveDirection = _lastMoveDirection;
            if (moveDirection.magnitude > 0.1f && CurrentSpeed > 0.1f)
            {
                float targetAngle = Mathf.Atan2(moveDirection.x, moveDirection.z) * Mathf.Rad2Deg;
                float smoothAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle,
                    ref _rotationVelocity, rotationSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothAngle, 0f);
            }
        }

        private void ApplyMovement()
        {
            _controller.Move(_velocity * Time.deltaTime);
        }

        private void UpdateAnimator()
        {
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetFloat("Speed", SpeedNormalized, 0.1f, Time.deltaTime);
                _animator.SetBool("IsGrounded", IsGrounded);
                _animator.SetBool("IsRunning", IsRunning);
                _animator.SetFloat("VerticalVelocity", _verticalVelocity);
            }
        }

        private void HandleFootsteps()
        {
            if (!IsGrounded || CurrentSpeed < 0.5f)
            {
                _footstepTimer = 0f;
                return;
            }

            float interval = IsRunning ? footstepIntervalRun : footstepIntervalWalk;
            _footstepTimer += Time.deltaTime;

            if (_footstepTimer >= interval)
            {
                _footstepTimer = 0f;
                if (footstepSource != null)
                {
                    footstepSource.pitch = Random.Range(0.9f, 1.1f);
                    footstepSource.Play();
                }
            }
        }

        private void OnJumped()
        {
            if (footstepSource != null)
            {
                footstepSource.pitch = 1.2f;
                footstepSource.Play();
            }
        }

        private void OnLanded()
        {
            // Landing effects could go here
        }

        // Public method: teleport player to position
        public void TeleportTo(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _velocity = Vector3.zero;
            _verticalVelocity = 0f;
            _controller.enabled = true;
        }

        // Public method: apply external force
        public void AddForce(Vector3 force)
        {
            _velocity += force;
        }
    }
}
