using UnityEngine;

namespace Game.CameraSystem
{
    /// <summary>
    /// Third-person follow camera with smooth damping, collision avoidance,
    /// cinematic tilt, and mobile-friendly adjustable distance.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Distance")]
        [SerializeField] private float defaultDistance = 5f;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 10f;
        [SerializeField] private float distanceSmoothTime = 0.3f;

        [Header("Rotation")]
        [SerializeField] private float rotationSmoothTime = 0.12f;
        [SerializeField] private float verticalAngleMin = 10f;
        [SerializeField] private float verticalAngleMax = 60f;
        [SerializeField] private float defaultVerticalAngle = 25f;
        [SerializeField] private float horizontalAngle = 0f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.3f;
        [SerializeField] private LayerMask collisionMask = -1;
        [SerializeField] private float collisionSmoothTime = 0.15f;

        [Header("Shake")]
        [SerializeField] private float moveShakeIntensity = 0.02f;
        [SerializeField] private float moveShakeSpeed = 8f;
        [SerializeField] private float runShakeMultiplier = 1.5f;

        [Header("Cinematic")]
        [SerializeField] private bool enableCinematicTilt = true;
        [SerializeField] private float tiltAmount = 2f;
        [SerializeField] private float tiltSpeed = 3f;

        // Input (set by UIController or external input)
        public Vector2 LookInput { get; set; }
        public float ZoomInput { get; set; }
        public float CurrentSpeed { get; set; }

        // Public state
        public float CurrentDistance => _currentDistance;
        public Vector3 TargetPosition => target != null ? target.position + targetOffset : Vector3.zero;

        // Smoothing state
        private float _currentDistance;
        private float _desiredDistance;
        private float _distanceVelocity;
        private float _currentVerticalAngle;
        private float _currentHorizontalAngle;
        private float _rotationVelocityX;
        private float _rotationVelocityY;
        private float _collisionDistance;
        private float _collisionVelocity;

        // Shake
        private float _shakeTimer;
        private float _shakeIntensity;

        // Cinematic tilt
        private Vector3 _lastTargetPosition;

        // Default rotation
        private Quaternion _baseRotation;
        private float _tiltAngle;

        private void Start()
        {
            _currentDistance = defaultDistance;
            _desiredDistance = defaultDistance;
            _currentVerticalAngle = defaultVerticalAngle;
            _currentHorizontalAngle = horizontalAngle;
            _collisionDistance = defaultDistance;
            _lastTargetPosition = TargetPosition;

            if (target == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                    target = player.transform;
            }

            ApplyPosition();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // Handle zoom input (mobile pinch)
            if (ZoomInput != 0f)
            {
                _desiredDistance = Mathf.Clamp(_desiredDistance - ZoomInput, minDistance, maxDistance);
                ZoomInput = 0f;
            }

            // Handle look input (mobile swipe)
            bool hasLookInput = LookInput.magnitude > 0.01f;
            if (hasLookInput)
            {
                _currentHorizontalAngle += LookInput.x * Time.deltaTime * 150f;
                _currentVerticalAngle += LookInput.y * Time.deltaTime * 150f;
                _currentVerticalAngle = Mathf.Clamp(_currentVerticalAngle, verticalAngleMin, verticalAngleMax);
                LookInput = Vector2.zero;
            }

            // Smooth distance
            _currentDistance = Mathf.SmoothDamp(_currentDistance, _desiredDistance,
                ref _distanceVelocity, distanceSmoothTime);

            // Collision check
            float collisionDist = CheckCollision(_currentDistance);
            _collisionDistance = Mathf.SmoothDamp(_collisionDistance, collisionDist,
                ref _collisionVelocity, collisionSmoothTime);

            float finalDistance = Mathf.Min(_currentDistance, _collisionDistance);

            // Shake calculation (from movement)
            UpdateShake();

            // Cinematic tilt
            if (enableCinematicTilt)
                UpdateTilt();

            // Calculate camera position
            Quaternion rotation = Quaternion.Euler(_currentVerticalAngle, _currentHorizontalAngle, 0f);
            Vector3 targetPos = TargetPosition;
            Vector3 offset = rotation * (Vector3.back * finalDistance);
            Vector3 desiredPosition = targetPos + offset;

            // Add shake offset
            desiredPosition += GetShakeOffset();

            // Set camera transform
            transform.position = desiredPosition;
            transform.LookAt(targetPos + Vector3.up * 0.5f);

            // Apply cinematic tilt
            if (enableCinematicTilt)
            {
                Vector3 euler = transform.eulerAngles;
                euler.z = Mathf.LerpAngle(euler.z, _tiltAngle, Time.deltaTime * tiltSpeed);
                transform.eulerAngles = euler;
            }

            _lastTargetPosition = targetPos;
        }

        private float CheckCollision(float distance)
        {
            Vector3 targetPos = TargetPosition;
            Vector3 direction = (transform.position - targetPos).normalized;

            if (Physics.SphereCast(targetPos, collisionRadius, direction,
                out RaycastHit hit, distance, collisionMask))
            {
                return Mathf.Max(hit.distance - 0.3f, 0.5f);
            }

            return distance;
        }

        private void UpdateShake()
        {
            float speed = CurrentSpeed;
            if (speed < 0.5f)
            {
                _shakeIntensity = 0f;
                _shakeTimer = 0f;
                return;
            }

            _shakeIntensity = moveShakeIntensity * (1f + (speed - 0.5f) * runShakeMultiplier);
            _shakeTimer += Time.deltaTime * moveShakeSpeed;
        }

        private Vector3 GetShakeOffset()
        {
            if (_shakeIntensity < 0.001f) return Vector3.zero;

            float x = Mathf.PerlinNoise(_shakeTimer * 1.3f, 0f) * 2f - 1f;
            float y = Mathf.PerlinNoise(_shakeTimer * 1.7f, 100f) * 2f - 1f;
            return new Vector3(x, y, 0f) * _shakeIntensity;
        }

        private void UpdateTilt()
        {
            Vector3 velocity = (TargetPosition - _lastTargetPosition) / Time.deltaTime;
            float lateralVelocity = Vector3.Dot(velocity, transform.right);
            _tiltAngle = Mathf.Lerp(_tiltAngle, -lateralVelocity * tiltAmount * 0.01f,
                Time.deltaTime * tiltSpeed);
            _tiltAngle = Mathf.Clamp(_tiltAngle, -tiltAmount, tiltAmount);
        }

        // Snap camera to target position (after teleport)
        public void SnapToTarget()
        {
            _distanceVelocity = 0f;
            _collisionVelocity = 0f;
            _currentDistance = _desiredDistance;
            _collisionDistance = _desiredDistance;
            ApplyPosition();
        }

        private void ApplyPosition()
        {
            if (target == null) return;

            Quaternion rotation = Quaternion.Euler(_currentVerticalAngle, _currentHorizontalAngle, 0f);
            Vector3 pos = TargetPosition + rotation * (Vector3.back * _currentDistance);
            transform.position = pos;
            transform.LookAt(TargetPosition);
        }

        // Public method to reset camera behind player
        public void ResetView()
        {
            if (target == null) return;
            Vector3 dirToTarget = (TargetPosition - transform.position).normalized;
            dirToTarget.y = 0f;
            if (dirToTarget.magnitude > 0.01f)
            {
                _currentHorizontalAngle = Mathf.Atan2(dirToTarget.x, dirToTarget.z) * Mathf.Rad2Deg + 180f;
            }
            _currentVerticalAngle = defaultVerticalAngle;
        }

        private void OnDrawGizmosSelected()
        {
            if (target == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(TargetPosition, collisionRadius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(TargetPosition, TargetPosition + (transform.position - TargetPosition).normalized * _currentDistance);
        }
    }
}
