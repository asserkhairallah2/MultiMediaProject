using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OrchardCatcher
{
    /// <summary>
    /// Single owner of run state, score, target harvest goal, lives, and high score.
    /// Other systems (UI, Spawner, Feedback, Basket) subscribe to its events.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string BestScorePrefsKey = "OrchardCatcher_BestScore";

        public static GameManager Instance { get; private set; }

        [Header("Rules & Balance")]
        [SerializeField] private int targetWinScore = 500;
        [SerializeField] private int startingLives = 3;

        public GameState State { get; private set; } = GameState.Title;
        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public int Lives { get; private set; }
        public bool NewBestThisRun { get; private set; }

        public int TargetScore => targetWinScore;
        public int MaxLives => startingLives;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int> OnScoreChanged;
        public event Action<int, int> OnLivesChanged;
        public event Action<ItemKind, int, Color, Vector3> OnFruitCollected;
        public event Action<ItemKind, int, int, Color, Vector3> OnHazardHit;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
            BestScore = Mathf.Clamp(PlayerPrefs.GetInt(BestScorePrefsKey, 0), 0, targetWinScore);
            Lives = startingLives;
            Score = 0;
        }

        private void Start()
        {
            SetState(GameState.Title);
            BroadcastStats();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Time.timeScale = 1f;
                Instance = null;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing)
                    PauseGame();
                else if (State == GameState.Paused)
                    ResumeGame();
            }
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            Score = 0;
            Lives = startingLives;
            NewBestThisRun = false;

            BroadcastStats();
            SetState(GameState.Playing);
        }

        public void RestartGame()
        {
            StartGame();
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            Score = 0;
            Lives = startingLives;
            NewBestThisRun = false;

            BroadcastStats();
            SetState(GameState.Title);
        }

        public void PauseGame()
        {
            if (State != GameState.Playing)
                return;

            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused)
                return;

            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
                PauseGame();
            else if (State == GameState.Paused)
                ResumeGame();
        }

        public void HandleItemCaught(FallingItem item)
        {
            if (item == null || State != GameState.Playing)
                return;

            Vector3 pos = item.transform.position;

            if (!item.IsHazard)
            {
                int points = Mathf.Max(1, item.ScoreDelta);
                Score = Mathf.Min(targetWinScore, Score + points);

                if (Score > BestScore)
                {
                    BestScore = Score;
                    NewBestThisRun = true;
                    PlayerPrefs.SetInt(BestScorePrefsKey, BestScore);
                    PlayerPrefs.Save();
                }

                OnFruitCollected?.Invoke(item.Kind, points, item.FeedbackColor, pos);
                OnScoreChanged?.Invoke(Score, targetWinScore);

                if (Score >= targetWinScore)
                {
                    SetState(GameState.Won);
                }
            }
            else
            {
                int penalty = item.ScoreDelta; // 0 or negative
                if (penalty < 0)
                {
                    Score = Mathf.Max(0, Score + penalty);
                    OnScoreChanged?.Invoke(Score, targetWinScore);
                }

                int dmg = Mathf.Max(1, item.LifeDamage);
                Lives = Mathf.Max(0, Lives - dmg);

                OnHazardHit?.Invoke(item.Kind, penalty, dmg, item.FeedbackColor, pos);
                OnLivesChanged?.Invoke(Lives, startingLives);

                if (Lives <= 0)
                {
                    SetState(GameState.GameOver);
                }
            }
        }

        private void BroadcastStats()
        {
            OnScoreChanged?.Invoke(Score, targetWinScore);
            OnLivesChanged?.Invoke(Lives, startingLives);
        }

        private void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(State);
        }
    }
}
