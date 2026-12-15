using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrchardCatcher
{
    /// <summary>
    /// Controls all uGUI screens (Title, Gameplay HUD, Pause/Settings, and Win/GameOver)
    /// driven strictly by GameManager events.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endPanel;
        [SerializeField] private CanvasGroup fadeOverlay;

        [Header("Title Screen")]
        [SerializeField] private TMP_Text titleBestScoreText;
        [SerializeField] private TMP_Text titlePromptText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button titleSettingsButton;

        [Header("Gameplay HUD")]
        [SerializeField] private TMP_Text hudScoreText;
        [SerializeField] private TMP_Text hudGoalText;
        [SerializeField] private Image hudProgressFill;
        [SerializeField] private Image[] heartImages;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private Button hudPauseButton;

        [Header("Pause & Settings Modal")]
        [SerializeField] private TMP_Text pauseHeaderText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Button resumeOrCloseButton;
        [SerializeField] private TMP_Text resumeButtonLabel;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseHomeButton;

        [Header("End Screen (Victory / Game Over)")]
        [SerializeField] private RectTransform endCardTransform;
        [SerializeField] private TMP_Text endBannerText;
        [SerializeField] private TMP_Text endSubtitleText;
        [SerializeField] private TMP_Text endFinalScoreText;
        [SerializeField] private TMP_Text endBestScoreText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button endMainMenuButton;

        private bool _settingsOpenedFromTitle;
        private int _displayedScore;
        private float _displayedFill;
        private Coroutine _scoreAnimRoutine;
        private Coroutine _fadeRoutine;
        private Coroutine _endPopRoutine;

        private void Awake()
        {
            WireButtonsAndSliders();
        }

        private void Start()
        {
            SyncSlidersFromAudio();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnScoreChanged += HandleScoreChanged;
                GameManager.Instance.OnLivesChanged -= HandleLivesChanged;
                GameManager.Instance.OnLivesChanged += HandleLivesChanged;

                ApplyScoreImmediate(GameManager.Instance.Score, GameManager.Instance.TargetScore);
                HandleLivesChanged(GameManager.Instance.Lives, GameManager.Instance.MaxLives);
                HandleStateChanged(GameManager.Instance.State);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
                GameManager.Instance.OnLivesChanged -= HandleLivesChanged;
            }
        }

        private void Update()
        {
            // Gentle interactive pulse on Title prompt text (craft-game-floors game-shell recipe)
            if (titlePanel != null && titlePanel.activeSelf && titlePromptText != null)
            {
                float alpha = Mathf.Lerp(0.55f, 1.0f, (Mathf.Sin(Time.unscaledTime * 3.8f) + 1f) * 0.5f);
                Color c = titlePromptText.color;
                c.a = alpha;
                titlePromptText.color = c;
            }
        }

        public void OpenSettingsFromTitle()
        {
            _settingsOpenedFromTitle = true;
            SyncSlidersFromAudio();

            if (pauseHeaderText != null)
                pauseHeaderText.text = "SETTINGS";
            if (resumeButtonLabel != null)
                resumeButtonLabel.text = "CLOSE";
            if (pauseRestartButton != null)
                pauseRestartButton.gameObject.SetActive(false);
            if (pauseHomeButton != null)
                pauseHomeButton.gameObject.SetActive(false);

            if (pausePanel != null)
                pausePanel.SetActive(true);
        }

        private void WireButtonsAndSliders()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    PlayTransitionFlash();
                    GameManager.Instance?.StartGame();
                });
            }

            if (titleSettingsButton != null)
            {
                titleSettingsButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    OpenSettingsFromTitle();
                });
            }

            if (hudPauseButton != null)
            {
                hudPauseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    GameManager.Instance?.PauseGame();
                });
            }

            if (resumeOrCloseButton != null)
            {
                resumeOrCloseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    if (_settingsOpenedFromTitle)
                    {
                        _settingsOpenedFromTitle = false;
                        if (pausePanel != null)
                            pausePanel.SetActive(false);
                    }
                    else
                    {
                        GameManager.Instance?.ResumeGame();
                    }
                });
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    PlayTransitionFlash();
                    GameManager.Instance?.RestartGame();
                });
            }

            if (pauseHomeButton != null)
            {
                pauseHomeButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    PlayTransitionFlash();
                    GameManager.Instance?.ReturnToTitle();
                });
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    PlayTransitionFlash();
                    GameManager.Instance?.RestartGame();
                });
            }

            if (endMainMenuButton != null)
            {
                endMainMenuButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayUiClick();
                    PlayTransitionFlash();
                    GameManager.Instance?.ReturnToTitle();
                });
            }

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.onValueChanged.AddListener(val =>
                {
                    AudioManager.Instance?.SetMusicVolume(val);
                });
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.onValueChanged.AddListener(val =>
                {
                    AudioManager.Instance?.SetSfxVolume(val);
                });
            }
        }

        private void SyncSlidersFromAudio()
        {
            if (AudioManager.Instance == null)
                return;

            if (musicVolumeSlider != null)
                musicVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }

        private void HandleStateChanged(GameState state)
        {
            _settingsOpenedFromTitle = false;

            if (titlePanel != null)
                titlePanel.SetActive(state == GameState.Title);
            if (hudPanel != null)
                hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            if (pausePanel != null)
                pausePanel.SetActive(state == GameState.Paused);
            if (endPanel != null)
                endPanel.SetActive(state == GameState.Won || state == GameState.GameOver);

            if (state == GameState.Title && GameManager.Instance != null)
            {
                if (titleBestScoreText != null)
                    titleBestScoreText.text = $"BEST HARVEST: {GameManager.Instance.BestScore}";
            }
            else if (state == GameState.Paused)
            {
                SyncSlidersFromAudio();
                if (pauseHeaderText != null)
                    pauseHeaderText.text = "GAME PAUSED";
                if (resumeButtonLabel != null)
                    resumeButtonLabel.text = "RESUME";
                if (pauseRestartButton != null)
                    pauseRestartButton.gameObject.SetActive(true);
                if (pauseHomeButton != null)
                    pauseHomeButton.gameObject.SetActive(true);
            }
            else if (state == GameState.Won || state == GameState.GameOver)
            {
                PopulateEndPanel(state == GameState.Won);
            }
        }

        private void PopulateEndPanel(bool won)
        {
            int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
            int best = GameManager.Instance != null ? GameManager.Instance.BestScore : 0;
            bool newBest = GameManager.Instance != null && GameManager.Instance.NewBestThisRun;

            if (endBannerText != null)
            {
                endBannerText.text = won ? "HARVEST COMPLETE!" : "GAME OVER!";
                endBannerText.color = won ? Palette.UiAccentGold : Palette.AppleRed;
            }

            if (endSubtitleText != null)
            {
                endSubtitleText.text = won
                    ? "Amazing catch! Your basket is overflowing with fresh fruit!"
                    : "Watch out for bombs and spoiled cores next time!";
            }

            if (endFinalScoreText != null)
                endFinalScoreText.text = $"SCORE: {score}";

            if (endBestScoreText != null)
                endBestScoreText.text = newBest ? $"BEST: {best}  (NEW!)" : $"BEST: {best}";

            if (endCardTransform != null && isActiveAndEnabled)
            {
                if (_endPopRoutine != null)
                    StopCoroutine(_endPopRoutine);

                endCardTransform.localScale = Vector3.one * 0.72f;
                _endPopRoutine = StartCoroutine(Ease.Tween(
                    0.30f,
                    t => { if (endCardTransform != null) endCardTransform.localScale = Vector3.LerpUnclamped(Vector3.one * 0.72f, Vector3.one, t); },
                    Ease.OutBack,
                    unscaled: true));
            }
        }

        private void HandleScoreChanged(int score, int target)
        {
            if (hudGoalText != null)
                hudGoalText.text = $"GOAL: {target}";

            float targetFill = target > 0 ? Mathf.Clamp01((float)score / target) : 0f;

            if (score == 0 || !isActiveAndEnabled)
            {
                ApplyScoreImmediate(score, target);
                return;
            }

            if (_scoreAnimRoutine != null)
                StopCoroutine(_scoreAnimRoutine);

            int startScore = _displayedScore;
            float startFill = _displayedFill;
            _scoreAnimRoutine = StartCoroutine(Ease.Tween(0.26f, t =>
            {
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(startScore, score, t));
                _displayedFill = Mathf.Lerp(startFill, targetFill, t);

                if (hudScoreText != null)
                    hudScoreText.text = _displayedScore.ToString();
                if (hudProgressFill != null)
                    hudProgressFill.fillAmount = _displayedFill;
            }, Ease.OutCubic, unscaled: true));
        }

        private void ApplyScoreImmediate(int score, int target)
        {
            if (_scoreAnimRoutine != null)
            {
                StopCoroutine(_scoreAnimRoutine);
                _scoreAnimRoutine = null;
            }

            _displayedScore = score;
            _displayedFill = target > 0 ? Mathf.Clamp01((float)score / target) : 0f;

            if (hudGoalText != null)
                hudGoalText.text = $"GOAL: {target}";
            if (hudScoreText != null)
                hudScoreText.text = score.ToString();
            if (hudProgressFill != null)
                hudProgressFill.fillAmount = _displayedFill;
        }

        private void HandleLivesChanged(int lives, int maxLives)
        {
            if (heartImages == null)
                return;

            for (int i = 0; i < heartImages.Length; i++)
            {
                Image img = heartImages[i];
                if (img == null)
                    continue;

                img.gameObject.SetActive(i < maxLives);
                bool full = i < lives;
                if (heartFullSprite != null && heartEmptySprite != null)
                    img.sprite = full ? heartFullSprite : heartEmptySprite;
                img.color = Palette.SpriteNeutral;
            }
        }

        private void PlayTransitionFlash()
        {
            if (fadeOverlay == null || !isActiveAndEnabled)
                return;

            if (_fadeRoutine != null)
                StopCoroutine(_fadeRoutine);

            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.blocksRaycasts = false;
            fadeOverlay.alpha = 0.42f;

            _fadeRoutine = StartCoroutine(Ease.Tween(0.24f, t =>
            {
                if (fadeOverlay != null)
                    fadeOverlay.alpha = Mathf.Lerp(0.42f, 0f, t);
            }, Ease.OutCubic, unscaled: true, onComplete: () =>
            {
                if (fadeOverlay != null)
                    fadeOverlay.gameObject.SetActive(false);
            }));
        }
    }
}
