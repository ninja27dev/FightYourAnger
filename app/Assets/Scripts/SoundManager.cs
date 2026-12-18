using UnityEngine;

namespace MugshotMayhem
{
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource bgmSource;
        private AudioSource sfxSource;

        private AudioClip punchClip;
        private AudioClip bonkClip;
        private AudioClip whooshClip;
        private AudioClip hitStopClip;
        private AudioClip coinClip;
        private AudioClip cheerClip;
        private AudioClip bgmLoopClip;

        public bool isMusicOn = true;
        private const string MUSIC_PREF_KEY = "MugshotMayhem_MusicOn";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                isMusicOn = (PlayerPrefs.GetInt(MUSIC_PREF_KEY, 1) == 1);
                SetupAudioSources();
                GenerateProceduralClips();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SetupAudioSources()
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.5f;
            bgmSource.mute = !isMusicOn;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.volume = 0.85f;
        }

        private void Start()
        {
            if (isMusicOn)
            {
                PlayBGM();
            }
        }

        private void GenerateProceduralClips()
        {
            punchClip = CreateToneClip("Punch", 140f, 60f, 0.12f, WaveType.NoiseBlend);
            bonkClip = CreateToneClip("Bonk", 440f, 220f, 0.20f, WaveType.Square);
            whooshClip = CreateToneClip("Whoosh", 300f, 150f, 0.15f, WaveType.Noise);
            hitStopClip = CreateToneClip("HitImpact", 180f, 40f, 0.18f, WaveType.Triangle);
            coinClip = CreateToneClip("Coin", 880f, 1320f, 0.14f, WaveType.Sine);
            cheerClip = CreateToneClip("Cheer", 520f, 780f, 0.45f, WaveType.Chirp);
            bgmLoopClip = CreateFunkChiptuneLoop();
        }

        public void PlayBGM()
        {
            if (bgmSource != null && bgmLoopClip != null)
            {
                bgmSource.clip = bgmLoopClip;
                if (isMusicOn)
                {
                    bgmSource.mute = false;
                    bgmSource.Play();
                }
                else
                {
                    bgmSource.mute = true;
                }
            }
        }

        public void SetMusicEnabled(bool enabled)
        {
            isMusicOn = enabled;
            PlayerPrefs.SetInt(MUSIC_PREF_KEY, isMusicOn ? 1 : 0);
            PlayerPrefs.Save();

            if (bgmSource != null)
            {
                bgmSource.mute = !isMusicOn;
                if (isMusicOn)
                {
                    if (!bgmSource.isPlaying) bgmSource.Play();
                }
                else
                {
                    bgmSource.Pause();
                }
            }
        }

        public void ToggleMusic()
        {
            SetMusicEnabled(!isMusicOn);
        }

        public void PlayPunch()
        {
            if (sfxSource != null && punchClip != null) sfxSource.PlayOneShot(punchClip, 0.9f);
            TriggerHaptic();
        }

        public void PlayBonk()
        {
            if (sfxSource != null && bonkClip != null) sfxSource.PlayOneShot(bonkClip, 1.0f);
            TriggerHaptic();
        }

        public void PlayWhoosh()
        {
            if (sfxSource != null && whooshClip != null) sfxSource.PlayOneShot(whooshClip, 0.6f);
        }

        public void PlayHeavyHit()
        {
            if (sfxSource != null && hitStopClip != null) sfxSource.PlayOneShot(hitStopClip, 1.0f);
            TriggerHaptic();
        }

        public void PlayCoin()
        {
            if (sfxSource != null && coinClip != null) sfxSource.PlayOneShot(coinClip, 0.7f);
        }

        public void PlayCheer()
        {
            if (sfxSource != null && cheerClip != null) sfxSource.PlayOneShot(cheerClip, 0.9f);
        }

        public void TriggerHaptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            try
            {
                Handheld.Vibrate();
            }
            catch {}
#endif
        }

        private enum WaveType { Sine, Square, Triangle, Noise, NoiseBlend, Chirp }

        private AudioClip CreateToneClip(string name, float startFreq, float endFreq, float duration, WaveType type)
        {
            int sampleRate = 22050;
            int totalSamples = (int)(sampleRate * duration);
            float[] samples = new float[totalSamples];
            System.Random rand = new System.Random(42);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / totalSamples;
                float currentFreq = Mathf.Lerp(startFreq, endFreq, t);
                float phase = 2f * Mathf.PI * currentFreq * (i / (float)sampleRate);
                float env = 1f - t; // decay envelope

                float sample = 0f;
                switch (type)
                {
                    case WaveType.Sine:
                        sample = Mathf.Sin(phase);
                        break;
                    case WaveType.Square:
                        sample = (Mathf.Sin(phase) > 0f) ? 0.7f : -0.7f;
                        break;
                    case WaveType.Triangle:
                        sample = Mathf.PingPong(phase / Mathf.PI, 1f) * 2f - 1f;
                        break;
                    case WaveType.Noise:
                        sample = ((float)rand.NextDouble() * 2f - 1f) * 0.8f;
                        break;
                    case WaveType.NoiseBlend:
                        sample = Mathf.Sin(phase) * 0.6f + ((float)rand.NextDouble() * 2f - 1f) * 0.4f;
                        break;
                    case WaveType.Chirp:
                        sample = Mathf.Sin(phase * (1f + Mathf.Sin(t * 15f) * 0.3f));
                        break;
                }

                samples[i] = sample * env;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateFunkChiptuneLoop()
        {
            // Upbeat bouncy 8-bar loop at 128 BPM
            int sampleRate = 22050;
            float bpm = 128f;
            float beatDuration = 60f / bpm;
            float totalDuration = beatDuration * 16f; // 16 beats = 4 bars
            int totalSamples = (int)(sampleRate * totalDuration);
            float[] samples = new float[totalSamples];

            // Funky bassline frequencies (D-minor slap/groove)
            float[] bassNotes = { 146.8f, 146.8f, 174.6f, 196.0f, 220.0f, 196.0f, 174.6f, 130.8f };

            for (int i = 0; i < totalSamples; i++)
            {
                float timeInSec = (float)i / sampleRate;
                float currentBeat = timeInSec / beatDuration;
                int noteIndex = ((int)(currentBeat * 2)) % bassNotes.Length;
                float freq = bassNotes[noteIndex];

                // Bass pulse
                float beatFraction = (currentBeat * 2f) % 1f;
                float bassEnv = Mathf.Clamp01(1f - beatFraction * 1.5f);
                float bassPhase = 2f * Mathf.PI * freq * timeInSec;
                float bass = ((Mathf.Sin(bassPhase) > 0f) ? 0.4f : -0.4f) * bassEnv;

                // Kick on beats 0, 1, 2, 3
                float kickFraction = currentBeat % 1f;
                float kickEnv = Mathf.Clamp01(1f - kickFraction * 4f);
                float kick = Mathf.Sin(2f * Mathf.PI * 65f * (1f - kickFraction) * timeInSec) * kickEnv * 0.5f;

                // Snare on beats 0.5, 1.5, 2.5, 3.5
                float snareBeat = (currentBeat + 0.5f) % 1f;
                float snareEnv = Mathf.Clamp01(1f - snareBeat * 3f);
                float snare = (((float)(i % 7) / 3.5f) - 1f) * snareEnv * 0.25f;

                samples[i] = Mathf.Clamp(bass * 0.4f + kick * 0.5f + snare * 0.3f, -0.95f, 0.95f);
            }

            AudioClip loop = AudioClip.Create("ChiptuneFunkBGM", totalSamples, 1, sampleRate, false);
            loop.SetData(samples, 0);
            return loop;
        }
    }
}
