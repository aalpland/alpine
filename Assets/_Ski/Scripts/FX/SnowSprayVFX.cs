using UnityEngine;

namespace AlpineSki
{
    /// <summary>Carving, fren ve inişte kar püskürtme (Shuriken, URP/HDRP materyali atanabilir).</summary>
    public class SnowSprayVFX : MonoBehaviour
    {
        public SkiController skier;
        public Material snowMaterial;
        public float maxRate = 500f;
        ParticleSystem spray, burst;
        Material fallbackMat;
        Texture2D fallbackTex;

        void Awake()
        {
            if (Application.isMobilePlatform) maxRate *= 0.4f;
            if (snowMaterial == null || snowMaterial.shader == null || snowMaterial.shader.name == "Hidden/InternalErrorShader")
                snowMaterial = SkiAtmosphere.CreateFallbackParticleMaterial(out fallbackMat, out fallbackTex);
            spray = Create("Spray", 2000);
            burst = Create("LandingBurst", 500);
        }

        void OnDestroy()
        {
            if (fallbackMat != null) Destroy(fallbackMat);
            if (fallbackTex != null) Destroy(fallbackTex);
        }

        void OnEnable() { if (skier != null) skier.Impact += OnImpact; }
        void OnDisable() { if (skier != null) skier.Impact -= OnImpact; }

        ParticleSystem Create(string name, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.gravityModifier = 0.7f;
            main.maxParticles = max;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.25f;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;

            if (snowMaterial != null) ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = snowMaterial;
            ps.Play();
            return ps;
        }

        void LateUpdate()
        {
            float intensity = 0f;
            if (skier.Grounded)
                intensity = Mathf.Max(skier.Skid, skier.Carve * 0.6f) * Mathf.Clamp01(skier.Speed / 15f)
                          * skier.Surface.sprayMultiplier;

            var emission = spray.emission;
            emission.rateOverTime = maxRate * intensity;

            if (intensity <= 0.01f) return;
            // Kar, virajın dışına ve yukarı savrulur.
            Vector3 n = skier.GroundNormal;
            Vector3 right = Vector3.Cross(n, skier.Forward);
            Vector3 outward = skier.Braking ? skier.Velocity.normalized : -right * Mathf.Sign(skier.Lean);
            spray.transform.position = skier.GroundPoint + n * 0.1f;
            spray.transform.rotation = Quaternion.LookRotation(outward + n * 0.8f);
        }

        void OnImpact(float impact)
        {
            burst.transform.position = skier.GroundPoint;
            burst.transform.rotation = Quaternion.LookRotation(skier.GroundNormal);
            burst.Emit(Mathf.RoundToInt(impact * 20f * skier.Surface.sprayMultiplier));
        }
    }
}
