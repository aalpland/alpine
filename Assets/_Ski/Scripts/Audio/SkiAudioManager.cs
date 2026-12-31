using UnityEngine;

namespace AlpineSki
{
    /// <summary>
    /// Rüzgar, kar ezilmesi, kenar kazıması ve buz modülasyonu.
    /// Klip atanmazsa prosedürel gürültü üretilir, böylece hemen test edilebilir.
    /// </summary>
    public class SkiAudioManager : MonoBehaviour
    {
        public SkiController skier;
        public AudioClip windLoop, snowLoop, scrapeLoop, iceLoop, landingClip;
        [Range(0f, 1f)] public float masterVolume = 0.8f;

        AudioSource wind, snow, scrape, ice, oneShot;
        AudioLowPassFilter snowFilter;

        void Awake()
        {
            wind = Loop("Wind", windLoop != null ? windLoop : Noise("wind", 0.03f, 1f));
            snow = Loop("Snow", snowLoop != null ? snowLoop : Noise("crunch", 0.35f, 0.15f));
            scrape = Loop("Scrape", scrapeLoop != null ? scrapeLoop : Noise("scrape", 0.8f, 1f));
            ice = Loop("Ice", iceLoop != null ? iceLoop : Noise("ice", 1f, 0.5f));
            ice.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 2500f;
            snowFilter = snow.gameObject.AddComponent<AudioLowPassFilter>();
            oneShot = gameObject.AddComponent<AudioSource>();
            if (landingClip == null) landingClip = Thud();
            if (GetComponent<AtariMusicPlayer>() == null) gameObject.AddComponent<AtariMusicPlayer>();
        }

        void OnEnable() => skier.Impact += OnImpact;
        void OnDisable() => skier.Impact -= OnImpact;
        void OnImpact(float impact) => oneShot.PlayOneShot(landingClip, Mathf.Clamp01(impact / 10f) * masterVolume);

        void Update()
        {
            if (Time.timeScale == 0f) { wind.volume = snow.volume = scrape.volume = ice.volume = 0f; return; }

            float s = Mathf.Clamp01(skier.Speed / 33f);
            float ground = skier.Grounded ? 1f : 0f;
            SnowType type = skier.Surface.type;

            Blend(wind, s * s * (skier.Grounded ? 0.8f : 1f), 0.6f + s * 0.9f);
            Blend(snow, ground * Mathf.Sqrt(s) * (type == SnowType.Ice ? 0.15f : 0.6f),
                  (type == SnowType.Powder ? 0.75f : 1f) + s * 0.4f);
            snowFilter.cutoffFrequency = type == SnowType.Powder ? 1200f : 6000f;

            float edge = Mathf.Max(skier.Skid, skier.Carve * 0.5f) * ground * Mathf.Clamp01(skier.Speed / 8f);
            float flutter = Mathf.PerlinNoise(Time.time * 9f, 0f);
            Blend(scrape, edge * (type == SnowType.Powder ? 0.35f : 0.8f), 0.85f + s * 0.3f);
            Blend(ice, type == SnowType.Ice ? ground * (0.2f * s + edge * 0.8f) : 0f, 0.9f + flutter * 0.35f);
        }

        void Blend(AudioSource source, float volume, float pitch)
        {
            source.volume = Mathf.Lerp(source.volume, volume * masterVolume, 8f * Time.deltaTime);
            source.pitch = pitch;
        }

        AudioSource Loop(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.volume = 0f;
            a.Play();
            return a;
        }

        // smooth: 0..1 alçak geçiren katsayı, density: çıtırtı yoğunluğu
        static AudioClip Noise(string name, float smooth, float density)
        {
            const int rate = 44100;
            var data = new float[rate * 2];
            var rng = new System.Random(name.GetHashCode());
            float value = 0f, peak = 0.001f;
            for (int i = 0; i < data.Length; i++)
            {
                float input = rng.NextDouble() < density ? (float)rng.NextDouble() * 2f - 1f : 0f;
                value += (input - value) * smooth;
                data[i] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }
            for (int i = 0; i < data.Length; i++) data[i] *= 0.6f / peak;
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Thud()
        {
            const int rate = 44100;
            var data = new float[rate / 3];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 18f);
            }
            var clip = AudioClip.Create("thud", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
