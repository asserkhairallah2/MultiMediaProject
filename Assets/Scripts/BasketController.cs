using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace OrchardCatcher
{
    /// <summary>
    /// Simple horizontal player controller for the orchard basket.
    /// Supports A/D, Left/Right Arrow keys, and Mouse/Touch horizontal dragging.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class BasketController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 12f;
        [SerializeField] private float horizontalPadding = 1.15f;
        [SerializeField] private float fixedY = -3.65f;

        [Header("Visual Life")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private SpriteRenderer basketRenderer;
        [SerializeField] private float maxTiltDegrees = 7f;
        [SerializeField] private float popScaleMultiplier = 1.2f;

        private Rigidbody2D _rb;
        private Camera _mainCamera;
        private Vector3 _baseVisualScale = Vector3.one;
        private Coroutine _popRoutine;
        private float _currentVelocityX;
        private GameState _lastState = GameState.Title;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.gravityScale = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (visualRoot == null)
                visualRoot = transform;
            if (basketRenderer == null)
                basketRenderer = GetComponentInChildren<SpriteRenderer>();

            _baseVisualScale = visualRoot.localScale;
            _mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
            ResetPosition();
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void Update()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;

            if (state == GameState.Title)
            {
                // Gentle decorative sway on the Title backdrop
                float idleX = Mathf.Sin(Time.unscaledTime * 0.9f) * 2.4f;
                SetClampedX(idleX);
                ApplyVisualMotion(Mathf.Cos(Time.unscaledTime * 0.9f) * 0.4f);
                return;
            }

            if (state != GameState.Playing)
            {
                ApplyVisualMotion(0f);
                return;
            }

            float prevX = transform.position.x;
            float nextX = prevX;

            // 1. Keyboard horizontal input (A/D or Left/Right Arrows)
            float keyAxis = ReadKeyboardAxis();
            if (Mathf.Abs(keyAxis) > 0.01f)
            {
                nextX += keyAxis * moveSpeed * Time.deltaTime;
            }
            // 2. Pointer / Mouse / Touch drag when pressing on the playfield (not on UI buttons)
            else if (TryReadPointerWorldX(out float targetWorldX))
            {
                nextX = Mathf.MoveTowards(prevX, targetWorldX, moveSpeed * 1.45f * Time.deltaTime);
            }

            SetClampedX(nextX);

            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            _currentVelocityX = Mathf.Clamp((transform.position.x - prevX) / (moveSpeed * dt), -1f, 1f);
            ApplyVisualMotion(_currentVelocityX);
        }

        public void ResetPosition()
        {
            Vector3 pos = new Vector3(0f, fixedY, 0f);
            transform.position = pos;
            if (_rb != null)
                _rb.position = new Vector2(pos.x, pos.y);
            if (visualRoot != null)
            {
                visualRoot.localScale = _baseVisualScale;
                visualRoot.localRotation = Quaternion.identity;
            }
            if (basketRenderer != null)
                basketRenderer.color = Palette.SpriteNeutral;
        }

        public void SetClampedX(float worldX)
        {
            float halfLimit = GetHalfHorizontalLimit();
            float clampedX = Mathf.Clamp(worldX, -halfLimit, halfLimit);
            Vector3 pos = new Vector3(clampedX, fixedY, 0f);
            transform.position = pos;
            if (_rb != null)
                _rb.position = new Vector2(clampedX, fixedY);
        }

        public void PlayCatchPop(bool isHazard)
        {
            if (!isActiveAndEnabled || visualRoot == null)
                return;

            if (_popRoutine != null)
                StopCoroutine(_popRoutine);

            _popRoutine = StartCoroutine(CatchPopRoutine(isHazard));
        }

        private IEnumerator CatchPopRoutine(bool isHazard)
        {
            if (isHazard)
            {
                if (basketRenderer != null)
                    basketRenderer.color = Palette.AppleRed;

                yield return Ease.Tween(0.18f, t =>
                {
                    float shake = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * 0.14f;
                    visualRoot.localScale = new Vector3(
                        _baseVisualScale.x * (1f - shake),
                        _baseVisualScale.y * (1f + shake),
                        _baseVisualScale.z);
                }, Ease.Linear, unscaled: false);

                if (basketRenderer != null)
                    basketRenderer.color = Color.white;
            }
            else
            {
                yield return Ease.Tween(0.08f, t =>
                {
                    float s = Mathf.Lerp(1f, popScaleMultiplier, t);
                    float sy = Mathf.Lerp(1f, 0.90f + (popScaleMultiplier - 1f) * 0.5f, t);
                    visualRoot.localScale = new Vector3(_baseVisualScale.x * s, _baseVisualScale.y * sy, _baseVisualScale.z);
                }, Ease.OutCubic, unscaled: false);

                yield return Ease.Tween(0.11f, t =>
                {
                    Vector3 popped = new Vector3(
                        _baseVisualScale.x * popScaleMultiplier,
                        _baseVisualScale.y * (0.90f + (popScaleMultiplier - 1f) * 0.5f),
                        _baseVisualScale.z);
                    visualRoot.localScale = Vector3.LerpUnclamped(popped, _baseVisualScale, t);
                }, Ease.OutBack, unscaled: false);
            }

            visualRoot.localScale = _baseVisualScale;
            _popRoutine = null;
        }

        private void HandleStateChanged(GameState state)
        {
            if ((state == GameState.Playing && _lastState != GameState.Paused) || state == GameState.Title)
            {
                ResetPosition();
            }
            _lastState = state;
        }

        private void ApplyVisualMotion(float normalizedMove)
        {
            if (visualRoot == null)
                return;

            float targetTilt = -normalizedMove * maxTiltDegrees;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetTilt);
            visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, targetRot, 14f * Time.unscaledDeltaTime);
        }

        private float GetHalfHorizontalLimit()
        {
            if (_mainCamera == null)
                return 7.5f;

            float halfWidth = _mainCamera.orthographicSize * _mainCamera.aspect;
            return Mathf.Max(1.5f, halfWidth - horizontalPadding);
        }

        private static float ReadKeyboardAxis()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
                return 0f;

            float axis = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)
                axis -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed)
                axis += 1f;
            return axis;
        }

        private bool TryReadPointerWorldX(out float worldX)
        {
            worldX = 0f;
            Pointer ptr = Pointer.current;
            if (ptr == null || !ptr.press.isPressed || _mainCamera == null)
                return false;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return false;

            Vector2 screenPos = ptr.position.ReadValue();
            if (screenPos.y > Screen.height * 0.86f)
                return false; // Ignore top HUD bar region

            Vector3 world = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));
            worldX = world.x;
            return true;
        }
    }
}
