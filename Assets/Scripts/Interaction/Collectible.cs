using UnityEngine;

namespace Game.Interaction
{
    /// <summary>
    /// Collectible item that floats and glows. Player can collect it for rewards.
    /// Supports bobbing animation, rotation, glow effects, and collection feedback.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Collectible : InteractableObject
    {
        [Header("Collectible Settings")]
        [SerializeField] private int value = 1;
        [SerializeField] private string collectibleId = "";
        [SerializeField] private bool respawn = false;
        [SerializeField] private float respawnTime = 10f;

        [Header("Visual")]
        [SerializeField] private float floatAmplitude = 0.3f;
        [SerializeField] private float floatSpeed = 1.5f;
        [SerializeField] private float rotationSpeed = 45f;
        [SerializeField] private Light pointLight;
        [SerializeField] private ParticleSystem collectEffect;

        [Header("Audio")]
        [SerializeField] private AudioClip collectSound;

        // Public
        public int Value => value;
        public string CollectibleId => collectibleId;

        // Callback
        public static System.Action<Collectible> OnAnyCollected;

        private Vector3 _basePosition;
        private float _floatOffset;
        private bool _isCollected;
        private Collider _colliderComponent;
        private MeshRenderer _meshRenderer;
        private AudioSource _audioSource;

        protected override void Awake()
        {
            base.Awake();
            _basePosition = transform.position;
            _colliderComponent = GetComponent<Collider>();
            _meshRenderer = GetComponent<MeshRenderer>();
            _audioSource = GetComponent<AudioSource>();

            if (_audioSource == null && collectSound != null)
                _audioSource = gameObject.AddComponent<AudioSource>();

            _floatOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Start()
        {
            // Randomize initial phase
            _floatOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        protected override void Update()
        {
            base.Update();

            if (_isCollected && !respawn) return;

            // Floating bobbing animation
            Vector3 pos = _basePosition;
            pos.y += Mathf.Sin((Time.time + _floatOffset) * floatSpeed) * floatAmplitude;
            transform.position = pos;

            // Slow rotation
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }

        public override void Interact(GameObject interactor)
        {
            if (_isCollected) return;

            _isCollected = true;
            CanInteract = false;

            // Hide visuals
            if (_meshRenderer != null)
                _meshRenderer.enabled = false;

            if (_colliderComponent != null)
                _colliderComponent.enabled = false;

            if (pointLight != null)
                pointLight.enabled = false;

            // Play effects
            if (collectEffect != null)
                collectEffect.Play();

            if (_audioSource != null && collectSound != null)
                _audioSource.PlayOneShot(collectSound);

            // Callbacks
            OnInteracted?.Invoke();
            OnAnyCollected?.Invoke(this);

            if (respawn)
            {
                Invoke(nameof(Respawn), respawnTime);
            }
            else
            {
                // Destroy after a delay if no respawn
                Destroy(gameObject, collectEffect != null ? collectEffect.main.duration + 0.5f : 0.5f);
            }
        }

        private void Respawn()
        {
            _isCollected = false;
            CanInteract = true;

            if (_meshRenderer != null)
                _meshRenderer.enabled = true;

            if (_colliderComponent != null)
                _colliderComponent.enabled = true;

            if (pointLight != null)
                pointLight.enabled = true;

            if (collectEffect != null)
                collectEffect.Stop();
        }
    }
}
