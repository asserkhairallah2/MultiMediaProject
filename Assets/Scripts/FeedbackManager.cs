using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace OrchardCatcher
{
    /// <summary>
    /// Handles visual game feel without allocations during play:
    /// - Single shared ParticleSystem emitting palette-colored droplets on catch/explosion
    /// - Pooled floating TextMeshPro score/hazard callouts
    /// - Subtle camera shake kick on bomb/hazard hits
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        [Header("Particle Burst")]
        [SerializeField] private ParticleSystem sharedBurstSystem;
        [SerializeField] private int fruitParticleCount = 12;
        [SerializeField] private int hazardParticleCount = 22;

        [Header("Floating Popups")]
        [SerializeField] private TMP_FontAsset popupFont;
        [SerializeField] private float popupRiseDistance = 0.9f;
        [SerializeField] private float popupDuration = 0.62f;

        [Header("Camera Kick")]
        [SerializeField] private float hazardShakeAmplitude = 0.16f;
        [SerializeField] private float hazardShakeDuration = 0.20f;

        private ObjectPool<TextMeshPro> _popupPool;
        private readonly System.Collections.Generic.List<TextMeshPro> _livePopups = new System.Collections.Generic.List<TextMeshPro>();
        private Camera _mainCamera;
        private Vector3 _cameraHomePos = new Vector3(0f, 0f, -10f);
        private Coroutine _shakeRoutine;
        private float _lastPopupTime = -10f;
        private int _rapidPopupChain;
        private GameState _lastState = GameState.Title;

        public ParticleSystem BurstSystem => sharedBurstSystem;

        private void Awake()
        {
            _mainCamera = Camera.main;
            if (_mainCamera != null)
                _cameraHomePos = _mainCamera.transform.position;

            _popupPool = new ObjectPool<TextMeshPro>(
                createFunc: CreatePopupInstance,
                actionOnGet: tmp =>
                {
                    tmp.gameObject.SetActive(true);
                    tmp.transform.localScale = Vector3.one;
                },
                actionOnRelease: tmp =>
                {
                    if (tmp != null)
                        tmp.gameObject.SetActive(false);
                },
                actionOnDestroy: tmp =>
                {
                    if (tmp != null)
                        Destroy(tmp.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 20);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnFruitCollected -= HandleFruitCollected;
                GameManager.Instance.OnFruitCollected += HandleFruitCollected;
                GameManager.Instance.OnHazardHit -= HandleHazardHit;
                GameManager.Instance.OnHazardHit += HandleHazardHit;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnFruitCollected -= HandleFruitCollected;
                GameManager.Instance.OnHazardHit -= HandleHazardHit;
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void HandleFruitCollected(ItemKind kind, int points, Color color, Vector3 worldPos)
        {
            int count = kind == ItemKind.GoldenStar ? fruitParticleCount + 10 : fruitParticleCount;
            EmitBurst(worldPos, color, count, 3.2f);

            string label = kind == ItemKind.GoldenStar ? $"+{points} BONUS!" : $"+{points}";
            Color textColor = kind == ItemKind.GoldenStar ? Palette.GoldenFruit : Palette.UiAccentGold;
            SpawnFloatingPopup(worldPos + Vector3.up * 0.55f, label, textColor, 5.2f);
        }

        private void HandleHazardHit(ItemKind kind, int penalty, int dmg, Color color, Vector3 worldPos)
        {
            EmitBurst(worldPos, color, hazardParticleCount, 4.6f);

            string label = kind == ItemKind.Bomb ? "BOOM! -1 LIFE" : $"SPOILED! {penalty}";
            SpawnFloatingPopup(worldPos + Vector3.up * 0.45f, label, Palette.AppleRed, 5.6f);

            TriggerCameraKick();
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Title || (state == GameState.Playing && _lastState != GameState.Paused))
            {
                ClearLivePopups();
            }
            else if (state == GameState.Won)
            {
                ClearLivePopups();
                EmitBurst(new Vector3(-2.5f, 1.5f, 0f), Palette.GoldenFruit, 24, 4.8f);
                EmitBurst(new Vector3(0f, 2.2f, 0f), Palette.AppleRed, 24, 4.8f);
                EmitBurst(new Vector3(2.5f, 1.5f, 0f), Palette.LeafGreen, 24, 4.8f);
            }
            _lastState = state;
        }

        private void ClearLivePopups()
        {
            StopAllCoroutines();
            _shakeRoutine = null;
            if (_mainCamera != null)
                _mainCamera.transform.position = _cameraHomePos;

            for (int i = _livePopups.Count - 1; i >= 0; i--)
            {
                TextMeshPro p = _livePopups[i];
                if (p != null && p.gameObject.activeSelf)
                    _popupPool?.Release(p);
            }
            _livePopups.Clear();
            _rapidPopupChain = 0;
        }

        public void EmitBurst(Vector3 worldPos, Color tint, int count, float speed)
        {
            if (sharedBurstSystem == null)
                return;

            Color opaqueTint = new Color(tint.r, tint.g, tint.b, 1f);
            for (int i = 0; i < count; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(speed * 0.45f, speed);
                var emitParams = new ParticleSystem.EmitParams
                {
                    position = new Vector3(worldPos.x, worldPos.y, 0f),
                    velocity = new Vector3(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 1.1f, 0f),
                    startColor = opaqueTint,
                    startSize = UnityEngine.Random.Range(0.18f, 0.34f),
                    startLifetime = UnityEngine.Random.Range(0.36f, 0.62f)
                };
                sharedBurstSystem.Emit(emitParams, 1);
            }
        }

        public void SpawnFloatingPopup(Vector3 startPos, string message, Color textColor, float fontSize)
        {
            if (_popupPool == null)
                return;

            if (Time.unscaledTime - _lastPopupTime < 0.22f)
                _rapidPopupChain = (_rapidPopupChain + 1) % 4;
            else
                _rapidPopupChain = 0;
            _lastPopupTime = Time.unscaledTime;

            Vector3 staggeredPos = startPos + Vector3.up * (_rapidPopupChain * 0.48f);

            TextMeshPro popup = _popupPool.Get();
            _livePopups.Add(popup);
            popup.text = message;
            popup.fontSize = fontSize;
            popup.color = textColor;
            popup.transform.position = new Vector3(staggeredPos.x, staggeredPos.y, 0f);

            StartCoroutine(AnimatePopupRoutine(popup, staggeredPos, textColor));
        }

        private IEnumerator AnimatePopupRoutine(TextMeshPro popup, Vector3 startPos, Color baseColor)
        {
            Vector3 endPos = startPos + Vector3.up * popupRiseDistance;

            yield return Ease.Tween(popupDuration, t =>
            {
                if (popup == null)
                    return;

                popup.transform.position = Vector3.Lerp(startPos, endPos, t);
                float popScale = t < 0.25f ? Mathf.Lerp(0.65f, 1.12f, t / 0.25f) : Mathf.Lerp(1.12f, 0.95f, (t - 0.25f) / 0.75f);
                popup.transform.localScale = Vector3.one * popScale;

                float alpha = t < 0.55f ? 1f : Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);
                popup.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }, Ease.OutCubic, unscaled: false);

            if (popup != null)
            {
                _livePopups.Remove(popup);
                if (popup.gameObject.activeSelf)
                    _popupPool?.Release(popup);
            }
        }

        private void TriggerCameraKick()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;
            if (_mainCamera == null)
                return;

            if (_shakeRoutine != null)
                StopCoroutine(_shakeRoutine);

            _shakeRoutine = StartCoroutine(CameraKickRoutine());
        }

        private IEnumerator CameraKickRoutine()
        {
            Transform camTr = _mainCamera.transform;

            yield return Ease.Tween(hazardShakeDuration, t =>
            {
                if (camTr == null)
                    return;

                float damper = 1f - t;
                float ox = Mathf.Sin(t * 48f) * hazardShakeAmplitude * damper;
                float oy = Mathf.Cos(t * 37f) * hazardShakeAmplitude * 0.65f * damper;
                camTr.position = _cameraHomePos + new Vector3(ox, oy, 0f);
            }, Ease.Linear, unscaled: true);

            if (camTr != null)
                camTr.position = _cameraHomePos;
            _shakeRoutine = null;
        }

        private TextMeshPro CreatePopupInstance()
        {
            GameObject go = new GameObject("FloatingPopup");
            go.transform.SetParent(transform, false);

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            if (popupFont != null)
                tmp.font = popupFont;

            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.sortingOrder = 25;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = Palette.OutlineDark;

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt != null)
                rt.sizeDelta = new Vector2(6f, 1.5f);

            return tmp;
        }
    }
}
