using UnityEngine;

namespace OrchardCatcher
{
    /// <summary>
    /// Attached to every falling Fruit or Hazard prefab.
    /// Moves downward, spins gently, catches on trigger contact with the Basket,
    /// and cleans itself up below the bottom of the screen.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class FallingItem : MonoBehaviour
    {
        [Header("Item Classification")]
        [SerializeField] private ItemKind kind = ItemKind.Apple;
        [SerializeField] private bool isHazard;
        [SerializeField] private int scoreDelta = 10;
        [SerializeField] private int lifeDamage;
        [SerializeField] private Color feedbackColor = new Color(0.91f, 0.25f, 0.25f, 1f);

        [Header("Motion")]
        [SerializeField] private float baseFallSpeed = 3.6f;
        [SerializeField] private float baseSpinDegrees = 38f;

        private Rigidbody2D _rb;
        private float _activeFallSpeed;
        private float _activeSpin;
        private float _despawnY = -6.5f;
        private bool _resolved;

        public ItemKind Kind => kind;
        public bool IsHazard => isHazard;
        public int ScoreDelta => scoreDelta;
        public int LifeDamage => lifeDamage;
        public Color FeedbackColor => feedbackColor;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _activeFallSpeed = baseFallSpeed;
            _activeSpin = baseSpinDegrees;
        }

        public void Initialize(float speedMultiplier, float spinSign, float despawnY)
        {
            _activeFallSpeed = baseFallSpeed * Mathf.Max(0.5f, speedMultiplier);
            _activeSpin = baseSpinDegrees * spinSign;
            _despawnY = despawnY;

            if (_rb != null)
                _rb.linearVelocity = new Vector2(0f, -_activeFallSpeed);
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.linearVelocity = new Vector2(0f, -_activeFallSpeed);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            transform.Rotate(0f, 0f, _activeSpin * Time.deltaTime);

            if (transform.position.y < _despawnY)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_resolved || other == null)
                return;

            BasketController basket = other.GetComponent<BasketController>();
            if (basket == null)
                basket = other.GetComponentInParent<BasketController>();

            if (basket == null)
                return;

            _resolved = true;

            if (GameManager.Instance != null)
                GameManager.Instance.HandleItemCaught(this);

            basket.PlayCatchPop(isHazard);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
