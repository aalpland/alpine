using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AlpineSki.EditorTools
{
    /// <summary>Tools > Alpine Ski > Görsel Paketi Ekle (Level01 açıkken).</summary>
    public static class VisualsBuilder
    {
        const string Dir = "Assets/_SkiVisuals/Generated";
        const string HeightPath = "Assets/_SkiVisuals/Heightmap.png";

        [MenuItem("Tools/Alpine Ski/Görsel Paketi Ekle")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Alpine Ski", "Bu işlem Play Mode sırasında çalıştırılamaz. Önce Play'i durdur.", "Tamam");
                return;
            }
            var scene = EditorSceneManager.GetActiveScene();
            SkiController skier = null;
            var slopes = new List<SnowSurface>();
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "SkiVisuals") { Object.DestroyImmediate(go); continue; }
                if (go.TryGetComponent(out SkiController k)) skier = k;
                if (go.TryGetComponent(out SnowSurface s)) slopes.Add(s);
            }
            var shader = Shader.Find("AlpineSki/SnowTess");
            if (skier == null || slopes.Count == 0 || shader == null)
            {
                EditorUtility.DisplayDialog("Alpine Ski", "Önce Level01 sahnesini aç; Console'da shader hatası olmasın.", "Tamam");
                return;
            }
            Directory.CreateDirectory(Dir);
            AssetDatabase.Refresh();
            Physics.SyncTransforms();

            // 1) Tessellation + scattering kar materyalleri
            var snow = new Dictionary<SnowType, Material>
            {
                { SnowType.Packed, Snow(shader, "TessPacked", new Color(0.86f, 0.9f, 0.95f), 0.012f, 0.8f) },
                { SnowType.Powder, Snow(shader, "TessPowder", new Color(0.95f, 0.95f, 0.97f), 0.02f, 1f) },
                { SnowType.Ice, Snow(shader, "TessIce", new Color(0.6f, 0.76f, 0.9f), 0f, 2.5f) }
            };
            foreach (var s in slopes)
            {
                SnowType type = s.profile != null ? s.profile.type : SnowType.Packed;
                s.GetComponent<MeshRenderer>().sharedMaterial = snow[type];
            }

            var root = new GameObject("SkiVisuals");
            var suit = Lit("RigSuit", new Color(0.8f, 0.1f, 0.08f));
            var dark = Lit("RigDark", new Color(0.05f, 0.05f, 0.07f));

            // 2) Rig
            var rig = root.AddComponent<SkierRig>();
            rig.skier = skier; rig.suit = suit; rig.dark = dark;
            rig.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/RealisticSkier.fbx");
            if (rig.modelPrefab == null)
                Debug.LogWarning("Alpine Ski: Assets/models/RealisticSkier.fbx bulunamadı; yer tutucu model kullanılacak.");

            // 3) Partikül, sis, motion blur
            var atmosphere = root.AddComponent<SkiAtmosphere>();
            atmosphere.skier = skier;
            var particleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Ski/Generated/SnowParticle.mat");
            if (particleMat == null)
                Debug.LogWarning("Alpine Ski: Assets/_Ski/Generated/SnowParticle.mat bulunamadı; önce 'Test Pisti Kur' çalıştırın.");
            atmosphere.particleMaterial = particleMat;

            // 4) Heightmap'ten dağlar
            var height = Heightmap();
            var rock = Lit("MountainSnow", new Color(0.78f, 0.82f, 0.9f));
            Mountain(root.transform, height, -1f, rock);
            Mountain(root.transform, height, 1f, rock);

            // 5) Instancing ile ağaç ve kaya serpme (FBX varsa gerçek modelleri kullan)
            var scatter = root.AddComponent<InstancedScatter>();
            var pinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/Pine.fbx");
            var boulderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/Boulder.fbx");
            var finishGatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/FinishGate.fbx");
            var rockObstaclePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/models/RockObstacle.fbx");

            var green = Lit("PineGreen", new Color(0.06f, 0.18f, 0.12f));
            var grey = Lit("RockGrey", new Color(0.22f, 0.23f, 0.26f));
            var pineFallback = pinePrefab == null ? Save(Pine(), "Pine") : null;
            var boulderFallback = boulderPrefab == null ? Save(Boulder(), "Boulder") : null;

            Random.InitState(7);
            for (int z = 0; z < 1300; z += 100)
            {
                if (pinePrefab != null) ScatterPrefab(scatter, pinePrefab, z, 90, 0.8f, 1.5f);
                else Scatter(scatter, pineFallback, green, z, 90, 1.5f, 3.5f);

                if (boulderPrefab != null) ScatterPrefab(scatter, boulderPrefab, z, 8, 0.7f, 1.5f);
                else Scatter(scatter, boulderFallback, grey, z, 8, 0.4f, 1.4f);
            }

            // 6) Bitiş takını FinishGate.fbx ile değiştir
            var finishComp = Object.FindAnyObjectByType<FinishLine>();
            if (finishComp != null && finishGatePrefab != null)
            {
                float fz = finishComp.transform.position.z;
                foreach (var go in scene.GetRootGameObjects())
                {
                    if ((go.name == "Cube" || go.name == "FinishGate") && Mathf.Abs(go.transform.position.z - fz) <= 1f)
                        Object.DestroyImmediate(go);
                }
                var gate = (GameObject)PrefabUtility.InstantiatePrefab(finishGatePrefab);
                gate.name = "FinishGate";
                gate.transform.position = new Vector3(0f, Ground(0f, fz), fz);
                gate.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // 7) LevelDirector'a RockObstacle.fbx referansını ata (varsa)
            var director = Object.FindAnyObjectByType<LevelDirector>();
            if (director != null && rockObstaclePrefab != null)
            {
                director.rockModelPrefab = rockObstaclePrefab;
                EditorUtility.SetDirty(director);
            }

            var light = RenderSettings.sun != null ? RenderSettings.sun : GameObject.Find("Sun")?.GetComponent<Light>();
            if (light != null) { light.shadows = LightShadows.Soft; light.shadowStrength = 0.85f; }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Alpine Ski: görsel paket ve 3D modeller eklendi.");
        }

        static float Ground(float x, float z)
        {
            var origin = new Vector3(x, 500f, Mathf.Clamp(z, 1f, 1299f));
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, 2000f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponent<SnowSurface>() != null) return hit.point.y;
            return Physics.Raycast(origin, Vector3.down, out RaycastHit fallback, 2000f, ~0, QueryTriggerInteraction.Ignore) ? fallback.point.y : 0f;
        }

        static void ScatterPrefab(InstancedScatter target, GameObject prefab, int z0, int count, float min, float max)
        {
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            if (filters.Length == 0) return;
            var matrices = new Matrix4x4[count];
            Bounds bounds = default;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(23f, 29.5f) * (Random.value < 0.5f ? -1f : 1f);
                float z = z0 + Random.Range(0f, 100f);
                var p = new Vector3(x, Ground(x, z) - 0.1f, z);
                matrices[i] = Matrix4x4.TRS(p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(min, max));
                if (i == 0) bounds = new Bounds(p, Vector3.one); else bounds.Encapsulate(p);
            }
            bounds.Expand(15f);
            foreach (var mf in filters)
            {
                if (mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                var mat = mr != null ? mr.sharedMaterial : null;
                if (mat == null) continue;
                if (!mat.enableInstancing) mat = EnsureInstancedCopy(mat);
                var childMatrices = new Matrix4x4[count];
                var localM = Matrix4x4.TRS(mf.transform.localPosition, mf.transform.localRotation, mf.transform.localScale);
                for (int i = 0; i < count; i++) childMatrices[i] = matrices[i] * localM;
                target.batches.Add(new InstancedScatter.Batch { mesh = mf.sharedMesh, material = mat, matrices = childMatrices, bounds = bounds });
            }
        }

        static void Scatter(InstancedScatter target, Mesh mesh, Material mat, int z0, int count, float min, float max)
        {
            var list = new Matrix4x4[count];
            Bounds bounds = default;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(23f, 29.5f) * (Random.value < 0.5f ? -1f : 1f);
                float z = z0 + Random.Range(0f, 100f);
                var p = new Vector3(x, Ground(x, z) - 0.2f, z);
                list[i] = Matrix4x4.TRS(p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * Random.Range(min, max));
                if (i == 0) bounds = new Bounds(p, Vector3.one); else bounds.Encapsulate(p);
            }
            bounds.Expand(15f);
            target.batches.Add(new InstancedScatter.Batch { mesh = mesh, material = mat, matrices = list, bounds = bounds });
        }

        // Kendi heightmap'ini Assets/_SkiVisuals/Heightmap.png olarak koyabilirsin (Read/Write açık).
        static Texture2D Heightmap()
        {
            var custom = AssetDatabase.LoadAssetAtPath<Texture2D>(HeightPath);
            if (custom != null && custom.isReadable) return custom;

            var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Mirror };
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float h = 0f, amp = 0.55f, f = 5f / 256f;
                    for (int o = 0; o < 5; o++, amp *= 0.5f, f *= 2f) // sırtlı (ridged) fBm
                        h += amp * (1f - Mathf.Abs(Mathf.PerlinNoise(x * f + 3.1f, y * f + 7.7f) * 2f - 1f));
                    tex.SetPixel(x, y, new Color(h, h, h));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, Dir + "/Heightmap.asset");
            return tex;
        }

        static void Mountain(Transform parent, Texture2D map, float side, Material mat)
        {
            const int nx = 36, nz = 176;
            var v = new Vector3[nx * nz];
            var t = new List<int>();
            for (int r = 0; r < nz; r++)
            {
                float z = -50f + r * 8f;
                float edge = Ground(side * 29.9f, z);
                for (int c = 0; c < nx; c++)
                {
                    float d = c * 6f;
                    float h = map.GetPixelBilinear(d / 300f + side * 0.3f, z / 500f).grayscale;
                    v[r * nx + c] = new Vector3(side * (30f + d), edge + Mathf.SmoothStep(0f, 1f, d / 120f) * h * 110f, z);
                    if (r == nz - 1 || c == nx - 1) continue;
                    int i = r * nx + c;
                    if (side > 0f) t.AddRange(new[] { i, i + nx, i + 1, i + 1, i + nx, i + nx + 1 });
                    else t.AddRange(new[] { i, i + 1, i + nx, i + 1, i + nx + 1, i + nx });
                }
            }
            var mesh = new Mesh { vertices = v };
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject("Mountain", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Save(mesh, side < 0f ? "MountainL" : "MountainR");
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // Prosedürel "sculpt": katmanlı, tırtıklı çam
        static Mesh Pine()
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int layer = 0; layer < 4; layer++)
            {
                float y = 0.3f + layer * 0.45f, radius = 0.75f - layer * 0.14f;
                for (int i = 0; i < 12; i++)
                {
                    float a = i / 12f * Mathf.PI * 2f, b = (i + 1) / 12f * Mathf.PI * 2f;
                    float ra = radius * (i % 2 == 0 ? 1f : 0.7f), rb = radius * (i % 2 == 0 ? 0.7f : 1f);
                    int n = v.Count;
                    v.Add(new Vector3(0f, y + 0.8f, 0f));
                    v.Add(new Vector3(Mathf.Cos(b) * rb, y, Mathf.Sin(b) * rb));
                    v.Add(new Vector3(Mathf.Cos(a) * ra, y, Mathf.Sin(a) * ra));
                    t.AddRange(new[] { n, n + 1, n + 2 });
                }
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Küreyi gürültüyle yontarak kaya
        static Mesh Boulder()
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var m = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(temp);
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++)
                v[i] *= 0.6f + Mathf.PerlinNoise(v[i].x * 4f + 5f, (v[i].y + v[i].z) * 4f + 5f) * 0.9f;
            m.vertices = v;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static Mesh Save(Mesh mesh, string name)
        {
            AssetDatabase.CreateAsset(mesh, Dir + "/" + name + ".asset");
            return mesh;
        }

        static Material Snow(Shader shader, string name, Color color, float displace, float sparkle)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Displace", displace);
            m.SetFloat("_Sparkle", sparkle);
            AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat");
            return m;
        }

        static Material EnsureInstancedCopy(Material source)
        {
            string safeName = string.Join("_", source.name.Split(Path.GetInvalidFileNameChars()));
            string path = $"{Dir}/Instanced_{safeName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                if (!existing.enableInstancing)
                {
                    existing.enableInstancing = true;
                    EditorUtility.SetDirty(existing);
                }
                return existing;
            }
            var copy = new Material(source) { enableInstancing = true };
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        static Material Lit(string name, Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(m, Dir + "/" + name + ".mat");
            return m;
        }
    }
}
