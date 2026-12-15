using UnityEngine;

namespace OrchardCatcher
{
    /// <summary>
    /// Procedural PCM audio synthesizer and static gain layer for Music & SFX.
    /// Generates crisp catch blips, hazard booms, win/lose stings, UI clicks, and a gentle orchard breeze loop
    /// at runtime with zero external audio asset dependencies.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MusicVolKey = "OrchardCatcher_MusicVol";
        private const string SfxVolKey = "OrchardCatcher_SfxVol";
        private const int SampleRate = 44100;
        private const float BaseAmbientGain = 0.16f;

        public static AudioManager Instance { get; private set; }

        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private AudioSource _pitchedBlipSource;

        private AudioClip _catchClip;
        private AudioClip _bonusCatchClip;
        private AudioClip _bombClip;
        private AudioClip _rottenClip;
        private AudioClip _winClip;
        private AudioClip _loseClip;
        private AudioClip _uiClickClip;
        private AudioClip _ambientClip;

        public float MusicVolume { get; private set; } = 0.55f;
        public float SfxVolume { get; private set; } = 0.85f;
        public AudioSource AmbientSource => _ambientSource;
        public AudioSource SfxSource => _sfxSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolKey, 0.55f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolKey, 0.85f));

            _ambientSource = CreateSource("AmbientSource", loop: true);
            _sfxSource = CreateSource("SfxSource", loop: false);
            _pitchedBlipSource = CreateSource("BlipSource", loop: false);

            SynthesizeAllClips();

            _ambientSource.clip = _ambientClip;
            ApplyVolumes();
            _ambientSource.Play();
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

            if (Instance == this)
                Instance = null;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolKey, MusicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxVolKey, SfxVolume);
            ApplyVolumes();
        }

        public void PlayUiClick()
        {
            if (_sfxSource != null && _uiClickClip != null && SfxVolume > 0.001f)
                _sfxSource.PlayOneShot(_uiClickClip, SfxVolume * 0.7f);
        }

        public void PlayCatch(bool isBonus = false)
        {
            if (_pitchedBlipSource == null || SfxVolume <= 0.001f)
                return;

            _pitchedBlipSource.pitch = UnityEngine.Random.Range(0.93f, 1.08f);
            AudioClip clip = isBonus ? _bonusCatchClip : _catchClip;
            if (clip != null)
                _pitchedBlipSource.PlayOneShot(clip, SfxVolume * 0.85f);
        }

        private void HandleFruitCollected(ItemKind kind, int points, Color col, Vector3 pos)
        {
            PlayCatch(kind == ItemKind.GoldenStar);
        }

        private void HandleHazardHit(ItemKind kind, int penalty, int dmg, Color col, Vector3 pos)
        {
            if (_sfxSource == null || SfxVolume <= 0.001f)
                return;

            AudioClip clip = kind == ItemKind.Bomb ? _bombClip : _rottenClip;
            if (clip != null)
                _sfxSource.PlayOneShot(clip, SfxVolume * 0.95f);
        }

        private void HandleStateChanged(GameState state)
        {
            ApplyVolumes();

            if (_sfxSource == null || SfxVolume <= 0.001f)
                return;

            if (state == GameState.Won && _winClip != null)
                _sfxSource.PlayOneShot(_winClip, SfxVolume * 0.9f);
            else if (state == GameState.GameOver && _loseClip != null)
                _sfxSource.PlayOneShot(_loseClip, SfxVolume * 0.9f);
        }

        private void ApplyVolumes()
        {
            if (_ambientSource != null)
            {
                bool ducked = GameManager.Instance != null && GameManager.Instance.State == GameState.Paused;
                float duckMult = ducked ? 0.5f : 1f;
                _ambientSource.volume = BaseAmbientGain * MusicVolume * duckMult;
            }
            if (_sfxSource != null)
                _sfxSource.volume = 1f;
            if (_pitchedBlipSource != null)
                _pitchedBlipSource.volume = 1f;
        }

        private AudioSource CreateSource(string childName, bool loop)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f; // Pure 2D audio
            return src;
        }

        private void SynthesizeAllClips()
        {
            _catchClip = BuildPitchSweepClip("CatchBlip", 0.095f, 780f, 1280f, 0.55f);
            _bonusCatchClip = BuildArpeggioClip("BonusCatch", new[] { 880f, 1108.7f, 1318.5f, 1760f }, 0.065f, 0.52f);
            _bombClip = BuildExplosionClip("BombBoom", 0.28f);
            _rottenClip = BuildPitchSweepClip("RottenThud", 0.20f, 310f, 145f, 0.55f, addVibrato: true);
            _winClip = BuildArpeggioClip("WinSting", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.125f, 0.55f);
            _loseClip = BuildArpeggioClip("LoseSting", new[] { 440f, 392f, 349.23f, 293.66f }, 0.135f, 0.50f);
            _uiClickClip = BuildUiClickClip("UiClick", 0.024f);
            _ambientClip = BuildAmbientLoopClip("OrchardAmbient", 5.0f);
        }

        private static AudioClip BuildPitchSweepClip(string name, float duration, float fStart, float fEnd, float amp, bool addVibrato = false)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, t);
                if (addVibrato)
                    freq += Mathf.Sin(t * Mathf.PI * 14f) * 24f;

                phase += (2f * Mathf.PI * freq) / SampleRate;
                float decay = Mathf.Pow(1f - t, 1.45f);
                float sample = (Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f) * amp * decay;
                data[i] = sample * EdgeEnvelope(i, count);
            }

            return ToClip(name, data);
        }

        private static AudioClip BuildArpeggioClip(string name, float[] notes, float noteLen, float amp)
        {
            int perNote = Mathf.Max(64, Mathf.RoundToInt(noteLen * SampleRate));
            int count = perNote * notes.Length;
            float[] data = new float[count];
            float phase = 0f;

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < perNote; i++)
                {
                    int idx = n * perNote + i;
                    float localT = (float)i / perNote;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float env = Mathf.Pow(1f - localT * 0.72f, 1.2f) * EdgeEnvelope(i, perNote);
                    data[idx] = (Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 2f) * 0.22f) * amp * env;
                }
            }

            return ToClip(name, data);
        }

        private static AudioClip BuildExplosionClip(string name, float duration)
        {
            int count = Mathf.Max(128, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[count];
            System.Random rng = new System.Random(1337);
            float phase = 0f;
            float filteredNoise = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(165f, 44f, Mathf.Pow(t, 0.55f));
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                filteredNoise = Mathf.Lerp(filteredNoise, white, 0.22f);

                float env = Mathf.Pow(1f - t, 1.65f);
                float sample = (Mathf.Sin(phase) * 0.65f + filteredNoise * 0.55f) * 0.7f * env;
                data[i] = Mathf.Clamp(sample * EdgeEnvelope(i, count), -0.95f, 0.95f);
            }

            return ToClip(name, data);
        }

        private static AudioClip BuildUiClickClip(string name, float duration)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[count];
            System.Random rng = new System.Random(42);
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                phase += (2f * Mathf.PI * 1050f) / SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.35f);
                float env = Mathf.Pow(1f - t, 2.2f);
                data[i] = (Mathf.Sin(phase) * 0.55f + lp * 0.45f) * 0.5f * env * EdgeEnvelope(i, count);
            }

            return ToClip(name, data);
        }

        private static AudioClip BuildAmbientLoopClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[count];
            System.Random rng = new System.Random(2026);
            float brown = 0f;

            // Exact integer cycles over `duration` so the loop is seamless
            float f1 = 261.63f; // C4
            float f2 = 329.63f; // E4
            float f3 = 392.00f; // G4

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float norm = (float)i / count;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                brown = Mathf.Clamp(brown + white * 0.02f, -0.5f, 0.5f) * 0.996f;

                float swell = 0.55f + 0.45f * Mathf.Sin(norm * 2f * Mathf.PI);
                float pad = (Mathf.Sin(2f * Mathf.PI * f1 * sec) * 0.40f
                           + Mathf.Sin(2f * Mathf.PI * f2 * sec) * 0.30f
                           + Mathf.Sin(2f * Mathf.PI * f3 * sec) * 0.25f) * 0.22f * swell;

                // Crossfade first/last 20ms for click-free looping
                float loopFade = EdgeEnvelope(i, count, 0.02f);
                data[i] = (pad + brown * 0.14f) * loopFade;
            }

            return ToClip(name, data);
        }

        private static float EdgeEnvelope(int index, int total, float fadeSec = 0.005f)
        {
            int fadeSamples = Mathf.Max(8, Mathf.RoundToInt(fadeSec * SampleRate));
            if (index < fadeSamples)
                return (float)index / fadeSamples;
            if (index > total - fadeSamples)
                return Mathf.Max(0f, (float)(total - index) / fadeSamples);
            return 1f;
        }

        private static AudioClip ToClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
