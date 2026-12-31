using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AlpineSki
{
    /// <summary>Hıza bağlı motion blur, kar yağışı, vadi sisi ve gölge ayarları.</summary>
    public class SkiAtmosphere : MonoBehaviour
    {
        public SkiController skier;
        public Material particleMaterial;
        [Range(0f, 1f)] public float maxMotionBlur = 0.5f;

        Camera cam;
        MotionBlur blur;
        VolumeProfile profile;
        ParticleSystem snowfall, mist;
        Material fallbackMat;
        Texture2D fallbackTex;

        void Start()
        {
            cam = Camera.main;
            if (cam == null || skier == null) return;
            bool mobile = Application.isMobilePlatform;

            if (!Application.isEditor && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.shadowDistance = mobile ? 40f : 120f;

            if (particleMaterial == null || particleMaterial.shader == null || particleMaterial.shader.name == "Hidden/InternalErrorShader")
                particleMaterial = CreateFallbackParticleMaterial(out fallbackMat, out fallbackTex);

            if (!mobile)
            {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var volume = gameObject.AddComponent<Volume>();
                volume.priority = 10f;
                profile = volume.profile;
                blur = profile.Add<MotionBlur>(true);
                blur.intensity.value = 0f;
            }

            snowfall = Create("Snowfall", new Vector3(40f, 2f, 40f), 0.03f, 0.09f, 7f,
                              mobile ? 120f : 450f, 1f, new Vector3(0.8f, -2f, 0f));
            mist = Create("Mist", new Vector3(80f, 4f, 80f), 12f, 25f, 10f,
                          mobile ? 2f : 6f, 0.06f, new Vector3(1.2f, 0f, 0f));
        }

        public static Material CreateFallbackParticleMaterial(out Material mat, out Texture2D tex)
        {
            tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));
                }
            tex.Apply();

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            return mat;
        }

        ParticleSystem Create(string name, Vector3 box, float minSize, float maxSize, float life,
                              float rate, float alpha, Vector3 wind)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new Color(1f, 1f, 1f, alpha);
            main.maxParticles = 4000;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = wind.x; vel.y = wind.y; vel.z = wind.z;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f),
                              new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.maxParticleSize = 3f;
            return ps;
        }

        void LateUpdate()
        {
            if (cam == null || skier == null || snowfall == null || mist == null) return;
            Vector3 ahead = cam.transform.position + skier.Velocity * 1.5f;
            snowfall.transform.position = ahead + Vector3.up * 8f;
            mist.transform.position = ahead + new Vector3(0f, -10f, 40f);
            if (blur != null) blur.intensity.value = maxMotionBlur * Mathf.InverseLerp(8f, 33f, skier.Speed);
        }

        void OnDestroy()
        {
            if (profile != null) Destroy(profile);
            if (fallbackMat != null) Destroy(fallbackMat);
            if (fallbackTex != null) Destroy(fallbackTex);
        }
    }
}
