using UnityEngine;

namespace AlpineSki
{
    /// <summary>
    /// Prosedürel 8-bit Atari müziği üreticisi (harici ses dosyası gerektirmez).
    /// Ritim kalıbı: dım dım dım tıs tıs | dım dım dım tıs | dım dım tıs tıs tıs | dım dım tıs tıs
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AtariMusicPlayer : MonoBehaviour
    {
        public static AtariMusicPlayer Instance { get; private set; }

        [Range(0f, 1f)] public float volume = 0.28f;
        [Range(90f, 240f)] public float bpm = 158f;
        [Tooltip("Başlangıçta otomatik çalsın mı?")]
        public bool playOnAwake = true;

        const string MuteKey = "ski_music_muted";
        const int SampleRate = 44100;

        // 1 = "dım" (Atari bas/kick), 0 = "tıs" (8-bit hi-hat)
        // dım dım dım tıs tıs | dım dım dım tıs | dım dım tıs tıs tıs | dım dım tıs tıs
        static readonly int[] Rhythm =
        {
            1, 1, 1, 0, 0,
            1, 1, 1, 0,
            1, 1, 0, 0, 0,
            1, 1, 0, 0
        };

        // İlk tekrar (A bölümü) - A minör retro Atari lead melodisi (MIDI nota numarası, 0 = es)
        static readonly int[] LeadA =
        {
            69, 72, 76, 0, 74,
            72, 69, 72, 0,
            74, 77, 0, 76, 0,
            72, 69, 0, 67
        };

        // İkinci tekrar (B bölümü) - hafif varyasyonlu melodik kapanış
        static readonly int[] LeadB =
        {
            69, 76, 79, 0, 76,
            74, 72, 74, 0,
            76, 79, 0, 81, 0,
            76, 74, 0, 72
        };

        // Bas notaları (her "dım" vuruşunda devreye girer)
        static readonly int[] BassA =
        {
            45, 45, 45, 0, 0,
            43, 43, 43, 0,
            41, 41, 0, 0, 0,
            40, 40, 0, 0
        };

        static readonly int[] BassB =
        {
            45, 45, 45, 0, 0,
            48, 48, 48, 0,
            41, 41, 0, 0, 0,
            43, 40, 0, 0
        };

        AudioSource source;
        AudioClip loopClip;
        bool muted;

        public bool IsMuted => muted;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;

            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;

            loopClip = BuildChiptuneLoop(bpm);
            source.clip = loopClip;
            source.volume = TargetVolume();

            if (playOnAwake)
                source.Play();
        }

        void Update()
        {
            if (source == null) return;
            source.volume = Mathf.MoveTowards(source.volume, TargetVolume(), 1.5f * Time.unscaledDeltaTime);
        }

        float TargetVolume()
        {
            if (muted) return 0f;
            return Time.timeScale == 0f ? volume * 0.35f : volume;
        }

        public void ToggleMute()
        {
            muted = !muted;
            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (loopClip != null) Destroy(loopClip);
        }

        static AudioClip BuildChiptuneLoop(float stepBpm)
        {
            // Her hece (dım / tıs) yarım vuruş (eighth-note) olarak çalar
            float stepSeconds = 30f / Mathf.Max(60f, stepBpm);
            int totalSteps = Rhythm.Length * 2; // A + B varyasyonları
            int stepSamples = Mathf.RoundToInt(stepSeconds * SampleRate);
            int totalSamples = stepSamples * totalSteps;
            float[] data = new float[totalSamples];

            var rng = new System.Random(1983); // Atari yılı :)

            for (int step = 0; step < totalSteps; step++)
            {
                int local = step % Rhythm.Length;
                bool isPhraseB = step >= Rhythm.Length;
                int isDim = Rhythm[local];
                int leadMidi = isPhraseB ? LeadB[local] : LeadA[local];
                int bassMidi = isPhraseB ? BassB[local] : BassA[local];

                float leadFreq = leadMidi > 0 ? MidiToHz(leadMidi) : 0f;
                float bassFreq = bassMidi > 0 ? MidiToHz(bassMidi) : 0f;

                int start = step * stepSamples;
                float leadPhase = 0f;
                float bassPhase = 0f;
                float kickPhase = 0f;
                float hatHeld = 0f;

                for (int i = 0; i < stepSamples; i++)
                {
                    float t = i / (float)SampleRate;
                    float u = i / (float)stepSamples;
                    float sample = 0f;

                    if (isDim == 1)
                    {
                        // "dım": hızlı aşağı pitch-sweep kick + kısa retro kare/üçgen bas
                        float kickFreq = 165f * Mathf.Exp(-t * 24f) + 52f;
                        kickPhase += kickFreq / SampleRate;
                        float kickEnv = Mathf.Exp(-t * 16f);
                        float kick = (kickPhase % 1f < 0.5f ? 1f : -1f) * 0.45f * kickEnv;
                        kick += Mathf.Sin(2f * Mathf.PI * kickPhase) * 0.35f * kickEnv;
                        sample += kick * 0.75f;

                        if (bassFreq > 0f)
                        {
                            bassPhase += bassFreq / SampleRate;
                            float bassEnv = Mathf.Exp(-t * 7.5f) * (1f - u * 0.25f);
                            // Atari üçgen-kare hibrit dalga
                            float tri = 2f * Mathf.Abs(2f * (bassPhase % 1f) - 1f) - 1f;
                            float sq = (bassPhase % 1f) < 0.25f ? 0.5f : -0.5f;
                            sample += (tri * 0.65f + sq * 0.35f) * bassEnv * 0.42f;
                        }
                    }
                    else
                    {
                        // "tıs": düşük örnekleme hızlı (bitcrushed) 8-bit hi-hat gürültüsü
                        if (i % 4 == 0)
                            hatHeld = (float)(rng.NextDouble() * 2.0 - 1.0);
                        float hatEnv = Mathf.Exp(-t * 36f);
                        sample += hatHeld * hatEnv * 0.40f;
                    }

                    // Üstte enerji veren %25 duty-cycle Atari/NES lead melodisi
                    if (leadFreq > 0f)
                    {
                        leadPhase += leadFreq / SampleRate;
                        float leadEnv = u < 0.04f ? u / 0.04f : Mathf.Exp(-t * 9.5f);
                        float pulse = (leadPhase % 1f) < 0.25f ? 1f : -1f;
                        sample += pulse * leadEnv * 0.22f;
                    }

                    // Hafif 8-bit kuantizasyon (Atari dokusu)
                    sample = Mathf.Round(Mathf.Clamp(sample, -1f, 1f) * 24f) / 24f;
                    data[start + i] = sample * 0.78f;
                }
            }

            var clip = AudioClip.Create("AtariLoop", totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float MidiToHz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }
}
