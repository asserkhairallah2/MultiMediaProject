using System;
using UnityEngine;

namespace OrchardCatcher
{
    /// <summary>
    /// Spawns weighted fruits and hazards above the top of the screen while Playing.
    /// Gently ramps spawn cadence and fall speed over time, and cleans up active items on reset.
    /// </summary>
    public class ItemSpawner : MonoBehaviour
    {
        [Serializable]
        public struct SpawnEntry
        {
            public FallingItem prefab;
            [Range(1, 100)] public int weight;
        }

        [Header("Spawn Table")]
        [SerializeField] private SpawnEntry[] spawnEntries;

        [Header("Timing & Difficulty Ramp")]
        [SerializeField] private float initialSpawnInterval = 0.90f;
        [SerializeField] private float minSpawnInterval = 0.46f;
        [SerializeField] private float maxSpeedMultiplier = 1.42f;
        [SerializeField] private float rampDurationSeconds = 70f;

        [Header("Playfield Bounds")]
        [SerializeField] private float spawnY = 5.85f;
        [SerializeField] private float despawnY = -6.35f;
        [SerializeField] private float horizontalMargin = 1.15f;
        [SerializeField] private float minSpacingFromLastX = 1.25f;

        private Camera _mainCamera;
        private float _spawnTimer;
        private float _runElapsed;
        private float _lastSpawnX;
        private GameState _lastState = GameState.Title;

        private void Awake()
        {
            _mainCamera = Camera.main;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                _lastState = GameManager.Instance.State;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
                return;

            _runElapsed += Time.deltaTime;
            _spawnTimer -= Time.deltaTime;

            if (_spawnTimer <= 0f)
            {
                float progress = rampDurationSeconds > 0.01f ? Mathf.Clamp01(_runElapsed / rampDurationSeconds) : 0f;
                float speedMult = Mathf.Lerp(1f, maxSpeedMultiplier, progress);

                SpawnOneItem(speedMult);

                float baseInterval = Mathf.Lerp(initialSpawnInterval, minSpawnInterval, progress);
                _spawnTimer = baseInterval * UnityEngine.Random.Range(0.85f, 1.15f);
            }
        }

        public FallingItem SpawnSpecificPrefab(FallingItem prefab, float worldX, float speedMultiplier = 1f)
        {
            if (prefab == null)
                return null;

            Vector3 pos = new Vector3(worldX, spawnY, 0f);
            FallingItem instance = Instantiate(prefab, pos, Quaternion.identity, transform);
            float spinSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            instance.Initialize(speedMultiplier, spinSign, despawnY);
            return instance;
        }

        public void ClearActiveItems()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
        }

        private void HandleStateChanged(GameState newState)
        {
            if (newState == GameState.Playing)
            {
                // Only reset & wipe items when starting a fresh run, not when resuming from Paused
                if (_lastState != GameState.Paused)
                {
                    ClearActiveItems();
                    _runElapsed = 0f;
                    _spawnTimer = 0.25f;
                    _lastSpawnX = 0f;
                }
            }
            else if (newState == GameState.Title || newState == GameState.Won || newState == GameState.GameOver)
            {
                ClearActiveItems();
            }

            _lastState = newState;
        }

        private void SpawnOneItem(float speedMultiplier)
        {
            FallingItem chosen = PickWeightedPrefab();
            if (chosen == null)
                return;

            if (_mainCamera == null)
                _mainCamera = Camera.main;

            float halfWidth = _mainCamera != null ? _mainCamera.orthographicSize * _mainCamera.aspect : 8.8f;
            float maxAbsX = Mathf.Max(1.5f, halfWidth - horizontalMargin);

            float x = UnityEngine.Random.Range(-maxAbsX, maxAbsX);
            if (Mathf.Abs(x - _lastSpawnX) < minSpacingFromLastX)
            {
                x = x >= _lastSpawnX ? _lastSpawnX + minSpacingFromLastX : _lastSpawnX - minSpacingFromLastX;
                if (Mathf.Abs(x) > maxAbsX)
                    x = -Mathf.Sign(x) * UnityEngine.Random.Range(0.3f, maxAbsX * 0.85f);
            }

            _lastSpawnX = x;
            SpawnSpecificPrefab(chosen, x, speedMultiplier);
        }

        private FallingItem PickWeightedPrefab()
        {
            if (spawnEntries == null || spawnEntries.Length == 0)
                return null;

            int totalWeight = 0;
            for (int i = 0; i < spawnEntries.Length; i++)
            {
                if (spawnEntries[i].prefab != null && spawnEntries[i].weight > 0)
                    totalWeight += spawnEntries[i].weight;
            }

            if (totalWeight <= 0)
                return null;

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int accum = 0;
            for (int i = 0; i < spawnEntries.Length; i++)
            {
                if (spawnEntries[i].prefab == null || spawnEntries[i].weight <= 0)
                    continue;

                accum += spawnEntries[i].weight;
                if (roll < accum)
                    return spawnEntries[i].prefab;
            }

            return spawnEntries[0].prefab;
        }
    }
}
