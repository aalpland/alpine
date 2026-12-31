using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlpineSki
{
    /// <summary>25 seviyeyi aynı sahne üzerinde kurar. Sahneye eklemek gerekmez.</summary>
    public class LevelDirector : MonoBehaviour
    {
        public const int MaxLevel = 25;
        public static int Level
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("level", 1), 1, MaxLevel);
            set => PlayerPrefs.SetInt("level", Mathf.Clamp(value, 1, MaxLevel));
        }
        public static int Unlocked
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("unlocked", 1), 1, MaxLevel);
            set => PlayerPrefs.SetInt("unlocked", Mathf.Clamp(value, 1, MaxLevel));
        }

        public GameObject rockModelPrefab;
        GameManager game;
        TextMeshProUGUI info, message;
        GameObject selector;
        RectTransform safe;
        float limit, finishZ, nextTimer = 6f;
        bool advancing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            var manager = FindAnyObjectByType<GameManager>();
            if (manager == null) return;
            var director = new GameObject("LevelDirector").AddComponent<LevelDirector>();
            director.game = manager;
            director.gameObject.AddComponent<FinishCelebration>().game = manager;
        }

        void Start()
        {
            int level = Level;
            float t = (level - 1f) / (MaxLevel - 1f); // 0 = en kolay, 1 = final
            finishZ = Mathf.Lerp(500f, 1150f, t);
            limit = finishZ / Mathf.Lerp(7f, 17f, t);  // gereken ortalama hız artar
            var random = new System.Random(level * 7919);

            SetSurfaces(t, new System.Random(42));
            MoveFinish();
            SpawnRocks(level, t, random);
            RenderSettings.fogDensity = Mathf.Lerp(0.003f, 0.011f, t); // görüş azalır
            BuildUI(level);
        }

        static float Ground(float x, float z)
        {
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 500f, z), Vector3.down, 2000f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponent<SnowSurface>() != null) return hit.point.y;
            return 0f;
        }

        void SetSurfaces(float t, System.Random random)
        {
            var found = new System.Collections.Generic.List<SnowSurface>();
            foreach (var go in game.gameObject.scene.GetRootGameObjects())
                if (go.TryGetComponent(out SnowSurface surface)) found.Add(surface);
            var slopes = found.ToArray();
            var profiles = new SurfaceProfile[3];
            var materials = new Material[3];
            var fallback = new SurfaceProfile[3];
            foreach (var s in slopes)
            {
                if (s.profile == null) // sahnede profil boşsa nesne adından yeniden oluştur
                {
                    SnowType missing = s.name.EndsWith("Ice") ? SnowType.Ice
                                     : s.name.EndsWith("Powder") ? SnowType.Powder : SnowType.Packed;
                    if (fallback[(int)missing] == null) fallback[(int)missing] = MakeProfile(missing);
                    s.profile = fallback[(int)missing];
                }
                profiles[(int)s.profile.type] = s.profile;
                materials[(int)s.profile.type] = s.GetComponent<Renderer>().sharedMaterial;
            }
            System.Array.Sort(slopes, (a, b) => a.GetComponent<Renderer>().bounds.min.z.CompareTo(b.GetComponent<Renderer>().bounds.min.z));

            // Sahnede hiç bulunmayan tipler için de profil hazır olsun.
            for (int i = 0; i < 3; i++)
                if (profiles[i] == null)
                {
                    profiles[i] = MakeProfile((SnowType)i);
                    materials[i] = slopes.Length > 0 ? slopes[0].GetComponent<Renderer>().sharedMaterial : null;
                }

            for (int i = 0; i < slopes.Length; i++)
            {
                double roll = random.NextDouble();
                float iceChance = Mathf.Max(0f, t - 0.15f) * 0.75f;
                SnowType type = i == 0 ? SnowType.Packed
                              : roll < iceChance ? SnowType.Ice
                              : roll < iceChance + 0.2f ? SnowType.Powder : SnowType.Packed;
                slopes[i].profile = profiles[(int)type];
                slopes[i].GetComponent<Renderer>().sharedMaterial = materials[(int)type];
            }
        }

        // Değerler SkiSceneBuilder'daki yüzeylerle aynı.
        static SurfaceProfile MakeProfile(SnowType type)
        {
            var p = ScriptableObject.CreateInstance<SurfaceProfile>();
            p.type = type;
            if (type == SnowType.Powder)
            {
                p.friction = 0.08f; p.edgeGrip = 1f; p.turnResponse = 0.7f; p.plowDrag = 0.035f;
                p.brakeFriction = 0.9f; p.sprayMultiplier = 2.2f; p.cameraRoughness = 0.5f;
            }
            else if (type == SnowType.Ice)
            {
                p.friction = 0.025f; p.edgeGrip = 0.55f; p.turnResponse = 0.85f;
                p.brakeFriction = 0.3f; p.sprayMultiplier = 0.35f; p.cameraRoughness = 1.8f;
            }
            return p;
        }

        void MoveFinish()
        {
            var finishComp = FindAnyObjectByType<FinishLine>();
            if (finishComp == null) return;
            var finish = finishComp.transform;
            float oldZ = finish.position.z;
            foreach (var go in game.gameObject.scene.GetRootGameObjects())
            {
                Transform o = go.transform; // kapı direkleri, tabela veya FinishGate modeli
                if ((go.name != "Cube" && go.name != "FinishGate") || Mathf.Abs(o.position.z - oldZ) > 1f) continue;
                Vector3 p = o.position;
                p.y += Ground(p.x, finishZ) - Ground(p.x, oldZ);
                p.z = finishZ;
                o.position = p;
            }
            finish.position = new Vector3(0f, Ground(0f, finishZ) + 10f, finishZ);
        }

        void SpawnRocks(int level, float t, System.Random random)
        {
            if (level < 4) return; // ilk üç seviye alışma
            var rockModel = rockModelPrefab != null ? rockModelPrefab : Resources.Load<GameObject>("RockObstacle");
            Material material = null;
            if (rockModel == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.2f, 0.2f, 0.23f));
                else material.color = new Color(0.2f, 0.2f, 0.23f);
            }

            float spacing = Mathf.Lerp(45f, 9f, t);
            float gap = Mathf.Lerp(11f, 5f, t); // her zaman açık kalan geçit genişliği
            float[] jumps = { 180f, 430f, 720f, 980f };

            for (float z = 60f; z < finishZ - 30f; z += spacing)
            {
                if (System.Array.Exists(jumps, j => z > j - 15f && z < j + 45f)) continue;
                float path = Mathf.Sin(z / 55f + level) * 9f;
                int count = 1 + (int)(t * 3f);
                for (int i = 0; i < count; i++)
                {
                    float x = (float)random.NextDouble() * 34f - 17f;
                    if (Mathf.Abs(x - path) < gap / 2f + 1f) x = path + (x < path ? -1f : 1f) * (gap / 2f + 1f);
                    float size = 1f + (float)random.NextDouble() * (0.6f + t);
                    float rz = z + (float)random.NextDouble() * 4f;

                    GameObject rock;
                    if (rockModel != null)
                    {
                        rock = Instantiate(rockModel);
                        rock.name = "Rock";
                        rock.transform.position = new Vector3(x, Ground(x, rz) - 0.05f, rz);
                        rock.transform.localScale = Vector3.one * (size * 0.85f);
                        rock.transform.rotation = Quaternion.Euler(0f, random.Next(360), 0f);
                        var col = rock.GetComponent<SphereCollider>();
                        if (col == null) col = rock.AddComponent<SphereCollider>();
                        col.center = new Vector3(0f, 0.55f, 0f);
                        col.radius = 0.65f;
                        col.isTrigger = true;
                    }
                    else
                    {
                        rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        rock.name = "Rock";
                        rock.transform.position = new Vector3(x, Ground(x, rz) + size * 0.15f, rz);
                        rock.transform.localScale = new Vector3(size * 1.2f, size * 0.8f, size);
                        rock.transform.rotation = Quaternion.Euler(0f, random.Next(360), random.Next(-15, 15));
                        rock.GetComponent<Renderer>().sharedMaterial = material;
                        rock.GetComponent<SphereCollider>().isTrigger = true;
                    }
                    rock.AddComponent<RockObstacle>();
                }
            }
        }

        void Update()
        {
            if (info == null) return;
            if (safe != null && Application.isMobilePlatform) MobileControls.ApplySafeArea(safe);
            bool menu = game.State == GameState.Menu;
            selector.SetActive(menu);
            float left = Mathf.Max(0f, limit - game.RaceTime);
            info.text = menu ? "" : $"SEVİYE {Level}/{MaxLevel}   Kalan {left:0} sn   Can {game.Lives}/{GameManager.MaxLives}";

            if (game.State == GameState.Playing && left <= 0f) game.Fail();

            if (game.State != GameState.Finished) message.text = "";
            else if (game.OutOfLives) message.text = "CANIN BİTTİ - TEKRAR DENE";
            else if (game.Failed) message.text = "SÜRE DOLDU - TEKRAR DENE";
            else if (Level == MaxLevel) message.text = "TEBRİKLER! FİNALİ KAZANDIN";
            else if (!advancing)
            {
                nextTimer -= Time.deltaTime;
                message.text = $"SEVİYE {Level + 1} GELİYOR... {Mathf.CeilToInt(nextTimer)}";
                if (nextTimer <= 0f) { advancing = true; game.NextLevel(); }
            }
        }

        void Select(int delta)
        {
            int next = Mathf.Clamp(Level + delta, 1, Unlocked);
            if (next == Level) return;
            Level = next;
            PlayerPrefs.Save();
            game.MainMenu(); // sahneyi yeni seviyeyle yeniden kur
        }

        void BuildUI(int level)
        {
            var canvas = new GameObject("LevelCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 5;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            safe = (RectTransform)new GameObject("Safe", typeof(RectTransform)).transform;
            safe.SetParent(canvas.transform, false);
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Transform root = safe;

            var top = new Vector2(0.5f, 1f);
            var mid = new Vector2(0.5f, 0.5f);
            info = Label(root, top, new Vector2(0f, -110f), 34);
            message = Label(root, new Vector2(0.5f, 0f), new Vector2(0f, 140f), 56);

            selector = new GameObject("Selector", typeof(RectTransform));
            selector.transform.SetParent(root, false);
            Label(selector.transform, mid, new Vector2(0f, 110f), 44).text =
                $"SEVİYE {level}/{MaxLevel}" + (level == MaxLevel ? " - FİNAL" : "");
            Arrow(selector.transform, "<", -300f, () => Select(-1));
            Arrow(selector.transform, ">", 300f, () => Select(1));
        }

        static TextMeshProUGUI Label(Transform parent, Vector2 anchor, Vector2 pos, int size)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(1200f, size * 1.4f);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static void Arrow(Transform parent, string symbol, float x, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject("Arrow", typeof(RectTransform), typeof(Image), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = new Vector2(x, 110f);
            rt.sizeDelta = new Vector2(100f, 72f);
            go.GetComponent<Image>().color = new Color(0.08f, 0.2f, 0.35f, 0.9f);
            go.GetComponent<Button>().onClick.AddListener(action);
            Label(go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, 44).text = symbol;
        }
    }
}
