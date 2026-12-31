using UnityEngine;

namespace AlpineSki
{
    /// <summary>Kodla kurulan eklemli iskelet: diz, kalça, gövde ve kollar hıza/dönüşe tepki verir.</summary>
    public class SkierRig : MonoBehaviour
    {
        public SkiController skier;
        public Material suit, dark;

        Transform hips, spine;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], arm = new Transform[2];
        float bend = 20f, impact;

        void Start()
        {
            if (skier == null || skier.visual == null) return;
            Transform root = skier.visual;
            foreach (Transform child in root) Destroy(child.gameObject); // yer tutucu modeli kaldır

            hips = Joint(root, "Hips", new Vector3(0f, 1f, 0f));
            spine = Joint(hips, "Spine", Vector3.zero);
            Part(spine, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.6f, 0.26f), suit, PrimitiveType.Capsule, 0.5f);
            Part(spine, new Vector3(0f, 0.76f, 0f), Vector3.one * 0.3f, dark, PrimitiveType.Sphere, 1f);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                thigh[i] = Joint(hips, "Thigh", new Vector3(s * 0.15f, 0f, 0f));
                Limb(thigh[i], 0.45f, 0.17f, suit);
                shin[i] = Joint(thigh[i], "Shin", new Vector3(0f, -0.45f, 0f));
                Limb(shin[i], 0.45f, 0.14f, dark);
                Transform foot = Joint(root, "Ski", new Vector3(s * 0.16f, 0.04f, 0.1f));
                Part(foot, Vector3.zero, new Vector3(0.1f, 0.03f, 1.75f), dark, PrimitiveType.Cube, 1f);

                arm[i] = Joint(spine, "Arm", new Vector3(s * 0.27f, 0.55f, 0f));
                Limb(arm[i], 0.55f, 0.11f, suit);
                Transform pole = Joint(arm[i], "Pole", new Vector3(0f, -0.55f, 0f));
                pole.localRotation = Quaternion.Euler(55f, 0f, 0f);
                Limb(pole, 1f, 0.025f, dark);
            }
            skier.Impact += OnImpact;
        }

        void OnDestroy() { if (skier != null) skier.Impact -= OnImpact; }
        void OnImpact(float force) => impact = Mathf.Clamp(force * 5f, 0f, 40f);

        void LateUpdate()
        {
            if (skier == null || hips == null) return;
            bool tuck = SkiInput.Tuck && skier.ControlEnabled;
            float target = !skier.Grounded ? 35f : tuck ? 55f : skier.Braking ? 40f : 20f + skier.Carve * 25f;
            bend = Mathf.Lerp(bend, Mathf.Min(65f, target + impact), 10f * Time.deltaTime);
            impact = Mathf.MoveTowards(impact, 0f, 60f * Time.deltaTime);

            hips.localPosition = new Vector3(0f, 0.1f + 0.9f * Mathf.Cos(bend * Mathf.Deg2Rad), 0f);
            spine.localRotation = Quaternion.Euler(bend * 0.8f, 0f, skier.Lean * 0.35f); // gövde dik kalmaya çalışır
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                thigh[i].localRotation = Quaternion.Euler(-bend, 0f, 0f);
                shin[i].localRotation = Quaternion.Euler(bend * 2f, 0f, 0f);
                arm[i].localRotation = Quaternion.Euler(tuck ? -100f : -35f, 0f, s * (skier.Grounded ? 18f : 65f));
            }
        }

        static Transform Joint(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static void Limb(Transform joint, float length, float width, Material m)
            => Part(joint, new Vector3(0f, -length / 2f, 0f), new Vector3(width, length, width), m, PrimitiveType.Cube, 1f);

        static void Part(Transform parent, Vector3 pos, Vector3 scale, Material m, PrimitiveType type, float yScale)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y * yScale, scale.z);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
