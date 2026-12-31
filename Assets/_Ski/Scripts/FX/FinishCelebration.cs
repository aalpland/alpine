using System.Collections.Generic;
using UnityEngine;

namespace AlpineSki
{
    /// <summary>Yarış başarıyla bitince konfeti altında dans eden 5 renkli sörfçüyü gösterir.</summary>
    public class FinishCelebration : MonoBehaviour
    {
        public GameManager game;

        class Dancer
        {
            public Transform root, body, leftArm, rightArm, leftLeg, rightLeg;
            public float phase;
            public Vector3 basePos;
        }

        readonly List<Dancer> dancers = new List<Dancer>();
        readonly List<Material> materials = new List<Material>();
        readonly List<Texture2D> textures = new List<Texture2D>();
        GameObject stage;
        Camera mainCam;
        SkiCameraRig camRig;
        AudioClip jingleClip;
        AudioSource musicSource;
        Vector3 camStartPos, camTargetPos;
        Quaternion camStartRot, camTargetRot;
        float blend;
        bool active;

        void Update()
        {
            if (game == null) return;
            if (!active && game.State == GameState.Finished && !game.Failed)
                StartCelebration();

            if (!active) return;

            if (mainCam != null && blend < 1f)
            {
                blend = Mathf.Min(1f, blend + Time.deltaTime * 1.4f);
                float ease = Mathf.SmoothStep(0f, 1f, blend);
                mainCam.transform.position = Vector3.Lerp(camStartPos, camTargetPos, ease);
                mainCam.transform.rotation = Quaternion.Slerp(camStartRot, camTargetRot, ease);
            }

            float t = Time.time;
            for (int i = 0; i < dancers.Count; i++)
            {
                var d = dancers[i];
                float p = t * 6.5f + d.phase;
                float bounce = Mathf.Abs(Mathf.Sin(p)) * 0.28f;
                float sway = Mathf.Sin(p * 0.5f) * 0.22f;

                d.root.localPosition = d.basePos + new Vector3(sway, bounce, 0f);
                d.root.localRotation = Quaternion.Euler(0f, Mathf.Sin(p * 0.5f) * 18f, 0f);
                d.body.localRotation = Quaternion.Euler(Mathf.Sin(p) * 8f, 0f, -Mathf.Sin(p * 0.5f) * 12f);

                d.leftArm.localRotation = Quaternion.Euler(0f, 0f, 130f + Mathf.Sin(p * 1.0f) * 38f);
                d.rightArm.localRotation = Quaternion.Euler(0f, 0f, -130f + Mathf.Sin(p * 1.0f + 1.1f) * 38f);
                d.leftLeg.localRotation = Quaternion.Euler(Mathf.Sin(p) * 16f, 0f, 0f);
                d.rightLeg.localRotation = Quaternion.Euler(-Mathf.Sin(p) * 16f, 0f, 0f);
            }
        }

        void StartCelebration()
        {
            active = true;
            mainCam = Camera.main;
            stage = new GameObject("CelebrationStage");
            stage.transform.SetParent(transform, false);

            Vector3 origin = game.skier != null ? game.skier.transform.position : Vector3.zero;
            Vector3 forward = game.skier != null && game.skier.Forward.sqrMagnitude > 0.01f
                ? Vector3.ProjectOnPlane(game.skier.Forward, Vector3.up).normalized
                : Vector3.forward;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;

            stage.transform.position = origin + forward * 9f;
            stage.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);

            // Kırmızı, Mavi, Yeşil, Siyah, Beyaz kıyafetli 5 sörfçü
            Color[] outfits =
            {
                new Color(0.90f, 0.14f, 0.14f), // Kırmızı
                new Color(0.12f, 0.40f, 0.94f), // Mavi
                new Color(0.14f, 0.74f, 0.28f), // Yeşil
                new Color(0.08f, 0.09f, 0.11f), // Siyah
                new Color(0.95f, 0.96f, 0.98f)  // Beyaz
            };
            Color[] boards =
            {
                new Color(1f, 0.80f, 0.12f),
                new Color(0.15f, 0.85f, 0.95f),
                new Color(0.98f, 0.45f, 0.12f),
                new Color(0.92f, 0.20f, 0.55f),
                new Color(0.25f, 0.65f, 1f)
            };

            Material skin = MakeMat(new Color(0.94f, 0.76f, 0.62f), 0.2f);
            Material dark = MakeMat(new Color(0.06f, 0.06f, 0.08f), 0.6f);

            for (int i = 0; i < outfits.Length; i++)
            {
                float x = (i - 2) * 1.9f;
                float z = -Mathf.Abs(i - 2) * 0.45f;
                var local = new Vector3(x, GroundOffset(stage.transform.TransformPoint(new Vector3(x, 0f, z)), origin.y), z);
                dancers.Add(CreateSurfer(stage.transform, local, MakeMat(outfits[i], 0.35f), MakeMat(boards[i], 0.65f), skin, dark, i * 1.25f));
            }

            CreateConfetti(stage.transform);
            PlayJingleBells();

            if (mainCam != null)
            {
                camStartPos = mainCam.transform.position;
                camStartRot = mainCam.transform.rotation;
                camTargetPos = stage.transform.TransformPoint(new Vector3(0f, 2.6f, 9.2f));
                camTargetRot = Quaternion.LookRotation(stage.transform.position + Vector3.up * 1.15f - camTargetPos, Vector3.up);

                camRig = mainCam.GetComponent<SkiCameraRig>();
                if (camRig != null) camRig.Frozen = true;
            }
        }

        static float GroundOffset(Vector3 worldPos, float fallbackY)
        {
            foreach (var hit in Physics.RaycastAll(worldPos + Vector3.up * 20f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponent<SnowSurface>() != null)
                    return hit.point.y - worldPos.y;
            return fallbackY - worldPos.y;
        }

        Dancer CreateSurfer(Transform parent, Vector3 localPos, Material suit, Material boardMat, Material skin, Material dark, float phase)
        {
            var root = new GameObject("Surfer").transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;

            // Sörf tahtası
            var board = Part(PrimitiveType.Cube, root, new Vector3(0f, 0.06f, 0f), new Vector3(0.58f, 0.07f, 2.15f), boardMat);
            board.localRotation = Quaternion.Euler(0f, 22f, 0f);

            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            body.localPosition = new Vector3(0f, 0.95f, 0f);

            // Gövde, baş ve güneş gözlüğü
            Part(PrimitiveType.Capsule, body, new Vector3(0f, 0.15f, 0f), new Vector3(0.46f, 0.45f, 0.30f), suit);
            Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.78f, 0f), Vector3.one * 0.36f, skin);
            Part(PrimitiveType.Cube, body, new Vector3(0f, 0.81f, 0.16f), new Vector3(0.28f, 0.08f, 0.08f), dark);

            // Kollar
            var leftArm = Joint(body, "LeftArm", new Vector3(-0.30f, 0.42f, 0f));
            Part(PrimitiveType.Capsule, leftArm, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.28f, 0.14f), suit);
            Part(PrimitiveType.Sphere, leftArm, new Vector3(0f, -0.46f, 0f), Vector3.one * 0.13f, skin);

            var rightArm = Joint(body, "RightArm", new Vector3(0.30f, 0.42f, 0f));
            Part(PrimitiveType.Capsule, rightArm, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.28f, 0.14f), suit);
            Part(PrimitiveType.Sphere, rightArm, new Vector3(0f, -0.46f, 0f), Vector3.one * 0.13f, skin);

            // Bacaklar
            var leftLeg = Joint(body, "LeftLeg", new Vector3(-0.14f, -0.18f, 0f));
            Part(PrimitiveType.Capsule, leftLeg, new Vector3(0f, -0.32f, 0f), new Vector3(0.17f, 0.36f, 0.17f), suit);

            var rightLeg = Joint(body, "RightLeg", new Vector3(0.14f, -0.18f, 0f));
            Part(PrimitiveType.Capsule, rightLeg, new Vector3(0f, -0.32f, 0f), new Vector3(0.17f, 0.36f, 0.17f), suit);

            return new Dancer
            {
                root = root,
                body = body,
                leftArm = leftArm,
                rightArm = rightArm,
                leftLeg = leftLeg,
                rightLeg = rightLeg,
                phase = phase,
                basePos = localPos
            };
        }

        void CreateConfetti(Transform parent)
        {
            var go = new GameObject("Confetti");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 7.5f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.gravityModifier = 0.22f;
            main.maxParticles = 600;
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.95f, 0.18f, 0.22f), 0.0f),
                    new GradientColorKey(new Color(1.00f, 0.84f, 0.15f), 0.2f),
                    new GradientColorKey(new Color(0.18f, 0.85f, 0.35f), 0.4f),
                    new GradientColorKey(new Color(0.18f, 0.52f, 1.00f), 0.6f),
                    new GradientColorKey(new Color(0.98f, 0.32f, 0.82f), 0.8f),
                    new GradientColorKey(Color.white, 1.0f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };

            var emission = ps.emission;
            emission.rateOverTime = 85f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(13f, 5f, 1f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f);
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var mat = MakeConfettiMat();
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Emit(120);
            ps.Play();
        }

        Material MakeMat(Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            materials.Add(m);
            return m;
        }

        Material MakeConfettiMat()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            textures.Add(tex);

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            var m = new Material(shader);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            materials.Add(m);
            return m;
        }

        static Transform Joint(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        void PlayJingleBells()
        {
            jingleClip = CreateJingleBellsClip();
            musicSource = stage.AddComponent<AudioSource>();
            musicSource.clip = jingleClip;
            musicSource.loop = true;
            musicSource.volume = 0.65f;
            musicSource.spatialBlend = 0f;
            musicSource.Play();
        }

        static AudioClip CreateJingleBellsClip()
        {
            const int rate = 44100;
            const float beat = 0.28f; // neşeli tempo (~107 BPM sekizlik/dörtlük hissi)

            // Notalar (MIDI benzeri frekans, süre vuruş cinsinden)
            (float hz, float beats)[] melody =
            {
                // Jingle bells, jingle bells, jingle all the way
                (659.25f, 1f), (659.25f, 1f), (659.25f, 2f),
                (659.25f, 1f), (659.25f, 1f), (659.25f, 2f),
                (659.25f, 1f), (783.99f, 1f), (523.25f, 1.5f), (587.33f, 0.5f), (659.25f, 4f),
                // Oh what fun it is to ride in a one-horse open sleigh
                (698.46f, 1f), (698.46f, 1f), (698.46f, 1.5f), (698.46f, 0.5f),
                (698.46f, 1f), (659.25f, 1f), (659.25f, 1f), (659.25f, 0.5f), (659.25f, 0.5f),
                (659.25f, 1f), (587.33f, 1f), (587.33f, 1f), (659.25f, 1f), (587.33f, 2f), (783.99f, 2f),
                // Jingle bells, jingle bells, jingle all the way
                (659.25f, 1f), (659.25f, 1f), (659.25f, 2f),
                (659.25f, 1f), (659.25f, 1f), (659.25f, 2f),
                (659.25f, 1f), (783.99f, 1f), (523.25f, 1.5f), (587.33f, 0.5f), (659.25f, 4f),
                // Oh what fun it is to ride in a one-horse open sleigh!
                (698.46f, 1f), (698.46f, 1f), (698.46f, 1.5f), (698.46f, 0.5f),
                (698.46f, 1f), (659.25f, 1f), (659.25f, 1f), (659.25f, 0.5f), (659.25f, 0.5f),
                (783.99f, 1f), (783.99f, 1f), (698.46f, 1f), (587.33f, 1f), (523.25f, 4f)
            };

            float totalBeats = 0f;
            foreach (var n in melody) totalBeats += n.beats;
            int totalSamples = Mathf.CeilToInt(totalBeats * beat * rate);
            var data = new float[totalSamples];

            int cursor = 0;
            for (int m = 0; m < melody.Length; m++)
            {
                int len = Mathf.CeilToInt(melody[m].beats * beat * rate);
                float freq = melody[m].hz;
                float bassFreq = freq * 0.25f;

                for (int i = 0; i < len && cursor + i < totalSamples; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * (4.2f / Mathf.Max(0.2f, melody[m].beats * beat)));
                    // Çan/zil tınısı (temel + 2. ve 3. harmonik)
                    float bell = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.22f
                               + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.08f;
                    // Hafif eşlik bası
                    float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * t) * Mathf.Exp(-t * 3.0f) * 0.2f;
                    data[cursor + i] += (bell * env + bass) * 0.5f;
                }
                cursor += len;
            }

            // Clip/patlama olmaması için normalize et
            float peak = 0.001f;
            for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.78f / peak;

            var clip = AudioClip.Create("JingleBells", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (camRig != null) camRig.Frozen = false;
            if (musicSource != null) musicSource.Stop();
            if (jingleClip != null) Destroy(jingleClip);
            foreach (var m in materials) if (m != null) Destroy(m);
            foreach (var t in textures) if (t != null) Destroy(t);
        }
    }
}
