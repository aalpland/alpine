using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AlpineSki.EditorTools
{
    /// <summary>Menü: Tools > Alpine Ski > Test Pisti Kur. Oynanabilir bir sahne üretir.</summary>
    public static class SkiSceneBuilder
    {
        const string Dir = "Assets/_Ski/Generated";
        const float Length = 1300f, HalfWidth = 30f, FinishZ = 1150f;
        static readonly float[] Jumps = { 180f, 430f, 720f, 980f };

        [MenuItem("Tools/Alpine Ski/Test Pisti Kur")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Alpine Ski", "Bu işlem Play Mode sırasında çalıştırılamaz. Önce Play'i durdur.", "Tamam");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Yüzeyler: ad, tip, sürtünme, tutuş, dönüş, batma, sprey, sarsıntı
            var packed = Profile("Packed", SnowType.Packed, 0.05f, 1.3f, 1f, 0f, 1f, 1f);
            var powder = Profile("Powder", SnowType.Powder, 0.08f, 1.0f, 0.7f, 0.035f, 2.2f, 0.5f);
            var ice = Profile("Ice", SnowType.Ice, 0.025f, 0.55f, 0.85f, 0f, 0.35f, 1.8f);

            var mats = new[]
            {
                Lit("SnowPacked", new Color(0.88f, 0.91f, 0.95f), 0.25f),
                Lit("SnowPowder", new Color(0.97f, 0.97f, 0.98f), 0.05f),
                Lit("SnowIce", new Color(0.62f, 0.78f, 0.9f), 0.85f)
            };
            var profiles = new[] { packed, powder, ice };
            int[] layout = { 0, 0, 1, 0, 2, 0, 1, 2, 0, 1, 0, 2, 0 };

            for (int i = 0; i < layout.Length; i++)
            {
                var go = new GameObject("Slope_" + i + "_" + profiles[layout[i]].type,
                    typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider), typeof(SnowSurface));
                Mesh mesh = Segment(i * 100f, (i + 1) * 100f);
                AssetDatabase.CreateAsset(mesh, Dir + "/Slope_" + i + ".asset");
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshCollider>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = mats[layout[i]];
                go.GetComponent<SnowSurface>().profile = profiles[layout[i]];
                go.isStatic = true;
            }

            // Oyuncu
            var player = new GameObject("Skier");
            player.transform.position = new Vector3(0f, Height(0f, 5f) + 0.05f, 5f);
            var capsule = player.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            var skier = player.AddComponent<SkiController>();
            skier.defaultSurface = packed;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(player.transform, false);
            skier.visual = visual;
            var suit = Lit("Suit", new Color(0.8f, 0.1f, 0.08f), 0.3f);
            var black = Lit("Ski", new Color(0.05f, 0.05f, 0.07f), 0.6f);
            Part(PrimitiveType.Capsule, visual, new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 0.6f, 0.4f), suit);
            Part(PrimitiveType.Sphere, visual, new Vector3(0f, 1.72f, 0f), Vector3.one * 0.32f, black);
            foreach (float x in new[] { -0.16f, 0.16f })
                Part(PrimitiveType.Cube, visual, new Vector3(x, 0.04f, 0.1f), new Vector3(0.1f, 0.03f, 1.75f), black);

            // Sistemler
            var systems = new GameObject("GameSystems");
            var score = systems.AddComponent<ScoreSystem>();
            score.skier = skier;
            var game = systems.AddComponent<GameManager>();
            game.skier = skier;
            game.score = score;
            systems.AddComponent<HUDController>().game = game;
            systems.AddComponent<SkiAudioManager>().skier = skier;
            var spray = systems.AddComponent<SnowSprayVFX>();
            spray.skier = skier;
            spray.snowMaterial = ParticleMaterial();
            var trail = systems.AddComponent<SkiTrail>();
            trail.skier = skier;
            trail.trailMaterial = Lit("Track", new Color(0.6f, 0.68f, 0.8f), 0.4f);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = player.transform.position + new Vector3(0f, 3f, -6f);
            camGo.AddComponent<SkiCameraRig>().skier = skier;

            // Gün batımı ışığı ve hafif sis
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.82f, 0.62f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(28f, -40f, 0f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.78f, 0.88f);
            RenderSettings.fogDensity = 0.004f;

            var finish = new GameObject("FinishLine", typeof(BoxCollider));
            finish.transform.position = new Vector3(0f, Height(0f, FinishZ) + 10f, FinishZ);
            var box = finish.GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(HalfWidth * 2f, 30f, 2f);
            finish.AddComponent<FinishLine>().game = game;
            foreach (float x in new[] { -12f, 12f })
                Part(PrimitiveType.Cube, null, new Vector3(x, Height(x, FinishZ) + 3f, FinishZ), new Vector3(0.5f, 6f, 0.5f), suit);
            Part(PrimitiveType.Cube, null, new Vector3(0f, Height(0f, FinishZ) + 6f, FinishZ), new Vector3(24f, 1f, 0.3f), suit);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Dir + "/Level01.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Dir + "/Level01.unity", true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Alpine Ski: Level01 hazır. Play'e bas, ardından Enter.");
        }

        static float Height(float x, float z)
        {
            float y = -0.325f * z + 9f * Mathf.Cos(z / 90f) - 9f;
            float edge = Mathf.Max(0f, Mathf.Abs(x) - 20f);
            y += edge * edge * 0.06f; // pist kenarı setleri
            foreach (float j in Jumps)
                if (z > j - 12f && z <= j)
                {
                    float t = (z - j + 12f) / 12f;
                    y += 2.2f * t * t * Mathf.Clamp01((7f - Mathf.Abs(x)) / 2f);
                }
            return y;
        }

        static Mesh Segment(float z0, float z1)
        {
            const int nx = 61;
            int nz = Mathf.RoundToInt(z1 - z0) + 1;
            var v = new Vector3[nx * nz];
            var uv = new Vector2[v.Length];
            var t = new int[(nx - 1) * (nz - 1) * 6];
            for (int r = 0; r < nz; r++)
                for (int c = 0; c < nx; c++)
                {
                    float x = -HalfWidth + c, z = z0 + r;
                    v[r * nx + c] = new Vector3(x, Height(x, z), z);
                    uv[r * nx + c] = new Vector2(x, z) * 0.2f;
                }
            int k = 0;
            for (int r = 0; r < nz - 1; r++)
                for (int c = 0; c < nx - 1; c++)
                {
                    int i = r * nx + c;
                    t[k++] = i; t[k++] = i + nx; t[k++] = i + 1;
                    t[k++] = i + 1; t[k++] = i + nx; t[k++] = i + nx + 1;
                }
            var m = new Mesh { vertices = v, uv = uv, triangles = t };
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        static SurfaceProfile Profile(string name, SnowType type, float friction, float grip,
                                      float turn, float plow, float sprayMul, float rough)
        {
            var p = ScriptableObject.CreateInstance<SurfaceProfile>();
            p.type = type; p.friction = friction; p.edgeGrip = grip; p.turnResponse = turn;
            p.plowDrag = plow; p.sprayMultiplier = sprayMul; p.cameraRoughness = rough;
            p.brakeFriction = type == SnowType.Ice ? 0.3f : type == SnowType.Powder ? 0.9f : 0.75f;
            AssetDatabase.CreateAsset(p, Dir + "/Surface_" + name + ".asset");
            return p;
        }

        static Material Lit(string name, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("HDRP/Lit") ?? Shader.Find("Standard");
            var m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat");
            return m;
        }

        static Material ParticleMaterial()
        {
            // Yumuşak kenarlı kar tanesi dokusu
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d)));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, Dir + "/SnowDot.asset");

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogWarning("URP particle shader yok: SnowSprayVFX > Snow Material'ı elle ata.");
                return null;
            }
            var m = new Material(shader);
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            AssetDatabase.CreateAsset(m, Dir + "/SnowParticle.mat");
            return m;
        }

        static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
