using UnityEngine;

namespace AlpineSki
{
    /// <summary>Takip kamerası: hıza duyarlı FOV, Perlin sarsıntı, iniş darbesi.</summary>
    [RequireComponent(typeof(Camera))]
    public class SkiCameraRig : MonoBehaviour
    {
        public SkiController skier;
        public float distance = 5.5f, height = 2.4f, smoothTime = 0.12f;
        public float baseFov = 60f, maxFov = 85f, topSpeed = 33f;
        public float shakeAngle = 0.7f;
        public LayerMask obstacleMask = ~0;
        [Header("1. Şahıs (First Person)")]
        public Vector3 firstPersonOffset = new Vector3(0f, 1.65f, 0.32f);
        public float firstPersonPitchOffset = 8f;
        public bool FirstPerson { get; private set; }
        public bool Frozen { get; set; }

        const string ViewKey = "cam_fp";
        Camera cam;
        Vector3 offsetVelocity, offset, heading = Vector3.forward;
        float kick, defaultNearClip;
        Quaternion fpRot = Quaternion.identity;

        void Awake()
        {
            cam = GetComponent<Camera>();
            defaultNearClip = cam.nearClipPlane;
            FirstPerson = PlayerPrefs.GetInt(ViewKey, 0) == 1;
            ApplyClipPlane();
        }
        void OnEnable() { if (skier != null) skier.Impact += OnImpact; }
        void OnDisable() { if (skier != null) skier.Impact -= OnImpact; }
        void Start()
        {
            offset = -heading * distance + Vector3.up * height;
            if (skier != null && skier.visual != null) fpRot = skier.visual.rotation;
        }
        void OnImpact(float impact) => kick = Mathf.Clamp01(impact / 12f);

        public void ToggleView() => SetFirstPerson(!FirstPerson);

        public void SetFirstPerson(bool enabled)
        {
            FirstPerson = enabled;
            PlayerPrefs.SetInt(ViewKey, enabled ? 1 : 0);
            ApplyClipPlane();
            if (enabled && skier != null)
                fpRot = skier.visual != null ? skier.visual.rotation : Quaternion.LookRotation(skier.Forward, Vector3.up);
        }

        void ApplyClipPlane()
        {
            if (cam != null) cam.nearClipPlane = FirstPerson ? 0.08f : defaultNearClip;
        }

        void LateUpdate()
        {
            if (Frozen) return;
            if (SkiInput.ToggleCamera) ToggleView();
            if (skier == null || Time.deltaTime <= 0f) return;

            float speed01 = Mathf.Clamp01(skier.Speed / topSpeed);
            float rough = skier.Grounded ? skier.Surface.cameraRoughness : 0.2f;
            float amp = shakeAngle * speed01 * speed01 * rough + kick * 3f;
            float t = Time.time * 22f;
            var shake = Quaternion.Euler(
                (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 2f * amp,
                (Mathf.PerlinNoise(0.3f, t) - 0.5f) * 2f * amp,
                -skier.Lean * 0.12f);

            if (FirstPerson)
            {
                Vector3 eye = skier.visual != null
                    ? skier.visual.TransformPoint(firstPersonOffset)
                    : skier.transform.position + Vector3.up * firstPersonOffset.y + skier.Forward * firstPersonOffset.z;
                transform.position = eye;

                Vector3 lookFwd = skier.visual != null ? skier.visual.forward : skier.Forward;
                Vector3 lookUp = skier.Grounded ? skier.GroundNormal : Vector3.up;
                if (lookFwd.sqrMagnitude < 0.001f) lookFwd = Vector3.forward;
                Quaternion targetRot = Quaternion.LookRotation(lookFwd, lookUp) * Quaternion.Euler(firstPersonPitchOffset, 0f, -skier.Lean * 0.2f);
                fpRot = Quaternion.Slerp(fpRot, targetRot, 14f * Time.deltaTime);
                transform.rotation = fpRot * shake;
            }
            else
            {
                Vector3 flatVel = Vector3.ProjectOnPlane(skier.Velocity, Vector3.up);
                Vector3 wanted = flatVel.sqrMagnitude > 4f ? flatVel.normalized : heading;
                heading = Vector3.Slerp(heading, wanted, 3f * Time.deltaTime).normalized;

                // Yalnızca ofset yumuşatılır; yüksek hızda kamera geride kalmaz.
                Vector3 targetOffset = -heading * (distance + speed01) + Vector3.up * height;
                offset = Vector3.SmoothDamp(offset, targetOffset, ref offsetVelocity, smoothTime);

                Vector3 pivot = skier.transform.position + Vector3.up * 1.2f;
                Vector3 pos = skier.transform.position + offset;
                Vector3 ray = pos - pivot;
                if (ray.sqrMagnitude > 0.0001f)
                {
                    foreach (var hit in Physics.RaycastAll(pivot, ray.normalized, ray.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
                        if (hit.collider.GetComponentInParent<SkiController>() == null && hit.distance < Vector3.Distance(pivot, pos))
                            pos = hit.point + hit.normal * 0.3f;
                }
                transform.position = pos;

                Quaternion look = Quaternion.LookRotation(pivot + heading * 4f - pos, Vector3.up);
                transform.rotation = look * shake;
            }

            kick = Mathf.MoveTowards(kick, 0f, 3f * Time.deltaTime);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(baseFov, maxFov, speed01), 4f * Time.deltaTime);
        }
    }
}
