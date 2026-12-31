using System;
using UnityEngine;

namespace AlpineSki
{
    /// <summary>
    /// Arcade-simülasyon kayak fiziği. Yerçekimi ve normal kuvvet PhysX'ten gelir;
    /// sürtünme, hava direnci, kenar tutuşu ve merkezkaç yükü burada hesaplanır.
    /// Kök nesne dönmez; yalnızca "visual" alt nesnesi döndürülür.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class SkiController : MonoBehaviour
    {
        [Header("Referanslar")]
        public Transform visual;
        public SurfaceProfile defaultSurface;
        public LayerMask groundMask = ~0;

        [Header("Aerodinamik")]
        public float mass = 80f;
        public float airDensity = 1.1f;
        public float dragAreaUpright = 0.55f;   // Cd*A (m²)
        public float dragAreaTuck = 0.30f;

        [Header("Kontrol")]
        public float turnRate = 85f;            // derece/s
        public float turnSnowResistance = 0.9f; // keskin dönüşte ek yavaşlama (m/s²)
        public float pushAcceleration = 3f;
        public float minJump = 3.5f, maxJump = 6.5f;
        public float airSpinRate = 270f, airPitchRate = 110f;

        [Header("İniş")]
        public float safeImpact = 7f;           // zemine dik hız (m/s)
        public float crashImpact = 14f;
        public float crashDuration = 2f;

        public bool ControlEnabled { get; set; }
        public bool ForceBrake { get; set; }
        public bool Grounded { get; private set; }
        public bool Braking { get; private set; }
        public bool Crashed => crashTimer > 0f;
        public float Speed => body.linearVelocity.magnitude;
        public float SpeedKmh => Speed * 3.6f;
        public float SlopeAngle { get; private set; }
        public float Skid { get; private set; }          // 0..1
        public float Carve { get; private set; }         // 0..1
        public float Balance { get; private set; } = 1f; // 0..1
        public float Lean { get; private set; }          // derece, + sağa
        public float AirTime { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public Vector3 GroundPoint { get; private set; }
        public Vector3 Forward { get; private set; } = Vector3.forward; // kayak yönü
        public Vector3 Velocity => body.linearVelocity;
        public SurfaceProfile Surface { get; private set; }

        /// <summary>(havada süre, dönülen derece, temiz iniş mi)</summary>
        public event Action<float, float, bool> Landed;
        public event Action<float> Impact;
        public event Action Fell;
        public event Action RockHit;

        Rigidbody body;
        float yaw, airPitch, spin, charge, crashTimer, ungroundedLock, brakeOffset, brakeSide = 1f;
        bool jumpWasHeld, jumpQueued;
        Vector3 lastAirVelocity;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = mass;
            body.linearDamping = 0f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // PhysX sürtünmesini kapat: sürtünme tamamen bu scriptte.
            GetComponent<CapsuleCollider>().material = new PhysicsMaterial("SkiNoFriction")
            {
                dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            yaw = transform.eulerAngles.y;
            transform.rotation = Quaternion.identity;
            Surface = defaultSurface != null ? defaultSurface : ScriptableObject.CreateInstance<SurfaceProfile>();
        }

        void Update()
        {
            // Zıplama: basılı tutarak yüklen, bırakınca sıçra.
            if (Crashed) { charge = 0f; jumpWasHeld = false; return; }
            bool held = ControlEnabled && SkiInput.JumpHeld;
            if (held) charge = Mathf.Min(1f, charge + Time.deltaTime * 2f);
            if (jumpWasHeld && !held && ControlEnabled) jumpQueued = true;
            jumpWasHeld = held;
        }

        void FixedUpdate()
        {
            if (body.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            ungroundedLock -= dt;
            if (crashTimer > 0f && (crashTimer -= dt) <= 0f) Balance = 0.6f;

            bool wasGrounded = Grounded;
            Grounded = CheckGround(out RaycastHit hit);
            float steer = ControlEnabled && !Crashed ? SkiInput.Steer : 0f;

            if (Grounded)
            {
                GroundNormal = hit.normal;
                GroundPoint = hit.point;
                SlopeAngle = Vector3.Angle(hit.normal, Vector3.up);
                var s = hit.collider.GetComponent<SnowSurface>();
                if (s != null && s.profile != null) Surface = s.profile;
                if (!wasGrounded) HandleLanding();
                AirTime = 0f;
                SimulateGround(steer, dt);
            }
            else
            {
                AirTime += dt;
                SimulateAir(steer, dt);
            }

            if (!Crashed) Balance = Mathf.MoveTowards(Balance, 1f, dt * 0.15f);
            if (jumpQueued) { charge = 0f; jumpQueued = false; }
            UpdateVisual(dt);
        }

        bool CheckGround(out RaycastHit hit)
        {
            hit = default;
            if (ungroundedLock > 0f) return false;
            Vector3 origin = body.position + Vector3.up * 0.8f;
            float reach = Grounded ? 0.9f : 0.62f; // yerdeyken küçük tümseklerde yapış
            if (!Physics.SphereCast(origin, 0.3f, Vector3.down, out hit, reach, groundMask, QueryTriggerInteraction.Ignore))
                return false;
            // Rampa ucunda zeminden hızla uzaklaşıyorsak "yerde" sayma (sıçrayış sönmesin).
            return Vector3.Dot(body.linearVelocity, hit.normal) < 2.5f;
        }

        void SimulateGround(float steer, float dt)
        {
            Vector3 n = GroundNormal;
            Vector3 v = body.linearVelocity;
            Vector3 along = Vector3.ProjectOnPlane(v, n);
            float speed = along.magnitude;
            SurfaceProfile s = Surface;

            Braking = (ControlEnabled && SkiInput.Brake && !Crashed) || ForceBrake;
            if (Mathf.Abs(steer) > 0.1f && !Braking) brakeSide = Mathf.Sign(steer);

            // Denge düşükse direksiyon zayıflar; yüksek hızda dönüş yarıçapı büyür.
            float authority = Mathf.Lerp(0.4f, 1f, Balance) * Mathf.Lerp(1f, 0.55f, speed / 35f);
            yaw += steer * turnRate * s.turnResponse * authority * dt;
            brakeOffset = Mathf.MoveTowards(brakeOffset, Braking ? 80f * brakeSide : 0f, 360f * dt);
            Forward = Vector3.ProjectOnPlane(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, n).normalized;

            // Normal ivme (N/m): eğim bileşeni.
            float normalAccel = Physics.gravity.magnitude * Mathf.Max(0.2f, n.y);
            float latAccel = 0f, slip = 0f;
            Vector3 dir = speed > 0.01f ? along / speed : Forward;

            // Carving: hız vektörü, kenar tutuşu kadar kayak yönüne döndürülür.
            if (speed > 0.5f && !Braking && !Crashed)
            {
                Vector3 target = Vector3.Dot(dir, Forward) >= 0f ? Forward : -Forward; // switch sürüş
                float angle = Vector3.SignedAngle(dir, target, n);
                float maxStep = s.edgeGrip * normalAccel / Mathf.Max(speed, 1f) * Mathf.Rad2Deg * dt;
                float step = Mathf.Clamp(angle, -maxStep, maxStep);
                dir = Quaternion.AngleAxis(step, n) * dir;
                latAccel = speed * step * Mathf.Deg2Rad / dt;
                slip = Mathf.Abs(angle - step);
            }

            // Merkezkaç: virajda kayaklara binen toplam yük sürtünmeyi artırır.
            float load = Mathf.Sqrt(normalAccel * normalAccel + latAccel * latAccel);
            float cdA = ControlEnabled && SkiInput.Tuck && !Braking ? dragAreaTuck : dragAreaUpright;

            float decel = s.friction * load
                        + 0.5f * airDensity * cdA * speed * speed / mass
                        + s.plowDrag * speed
                        + s.skidResistance * Mathf.Sin(Mathf.Min(slip, 90f) * Mathf.Deg2Rad) * normalAccel
                        + turnSnowResistance * Mathf.Abs(latAccel) / normalAccel;
            if (Braking) decel += s.brakeFriction * normalAccel;
            if (Crashed) decel += 6f;

            Vector3 result = dir * Mathf.Max(0f, speed - decel * dt);
            if (ControlEnabled && SkiInput.Tuck && speed < 5f && !Crashed) result += Forward * pushAcceleration * dt;

            float vn = Mathf.Min(Vector3.Dot(v, n), 0.5f);
            body.linearVelocity = result + n * vn;

            Skid = Braking ? Mathf.Clamp01(speed / 12f) : Mathf.Clamp01(slip / 30f);
            Carve = Mathf.Clamp01(Mathf.Abs(latAccel) / (normalAccel * 0.9f));
            Lean = Mathf.Lerp(Lean, Mathf.Clamp(Mathf.Atan2(latAccel, normalAccel) * Mathf.Rad2Deg, -50f, 50f), 8f * dt);

            // Buzda sert dönüş dengeyi yer.
            if (s.type == SnowType.Ice && slip > 20f && speed > 12f) Balance -= 0.35f * dt;
            if (Balance <= 0f && !Crashed) Crash();

            if (jumpQueued && !Crashed)
            {
                body.linearVelocity += Vector3.Lerp(n, Vector3.up, 0.5f) * Mathf.Lerp(minJump, maxJump, charge);
                charge = 0f;
                ungroundedLock = 0.2f;
                Grounded = false;
            }
        }

        void SimulateAir(float steer, float dt)
        {
            Braking = false;
            Skid = Carve = 0f;
            Vector3 v = body.linearVelocity;
            v -= v * (0.5f * airDensity * dragAreaUpright * v.magnitude / mass) * dt;
            body.linearVelocity = v;
            lastAirVelocity = v;

            yaw += steer * airSpinRate * dt;
            spin += steer * airSpinRate * dt;

            // Havada burun hafifçe düşer ve titrer; oyuncu W/S ile düzeltir.
            if (AirTime > 0.2f)
            {
                airPitch += (8f + (Mathf.PerlinNoise(Time.time * 1.3f, 0f) - 0.5f) * 40f) * dt;
                if (ControlEnabled && !Crashed)
                {
                    if (SkiInput.Brake) airPitch -= airPitchRate * dt; // burnu kaldır
                    if (SkiInput.Tuck) airPitch += airPitchRate * dt;  // burnu indir
                }
            }
            airPitch = Mathf.Clamp(airPitch, -75f, 75f);
            Forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Lean = Mathf.Lerp(Lean, 0f, 3f * dt);
        }

        void HandleLanding()
        {
            Vector3 n = GroundNormal;
            Vector3 flat = Vector3.ProjectOnPlane(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, n).normalized;
            float pitch = airPitch, turned = Mathf.Abs(spin), air = AirTime;
            airPitch = spin = 0f;
            if (air < 0.25f || Crashed) return;

            float impact = Mathf.Max(0f, -Vector3.Dot(lastAirVelocity, n));
            // Yamaç boyunca burun açısı ile gövde pitch'i arasındaki fark.
            float slopePitch = -Mathf.Asin(Mathf.Clamp(flat.y, -1f, 1f)) * Mathf.Rad2Deg;
            float pitchError = Mathf.Abs(Mathf.DeltaAngle(pitch, air > 0.5f ? slopePitch : 0f));
            Vector3 travel = Vector3.ProjectOnPlane(lastAirVelocity, n);
            float headingError = travel.sqrMagnitude > 1f ? Vector3.Angle(flat, travel) : 0f;
            headingError = Mathf.Min(headingError, 180f - headingError);

            float severity = Mathf.InverseLerp(safeImpact * 0.5f, crashImpact, impact) * 1.5f
                           + pitchError / 45f + headingError / 60f;
            Impact?.Invoke(impact);

            if (impact >= crashImpact || severity > 2f) { Crash(); Landed?.Invoke(air, turned, false); return; }

            bool clean = severity <= 1f && impact <= safeImpact * 1.3f;
            if (!clean)
            {
                body.linearVelocity *= Mathf.Lerp(0.85f, 0.55f, severity - 1f);
                Balance -= 0.25f * Mathf.Max(1f, severity);
                if (Balance <= 0f) Crash();
            }
            Landed?.Invoke(air, turned, clean && !Crashed);
        }

        /// <summary>Engele çarpınca çağrılır: düşürmez, can düşürür.</summary>
        public void HitObstacle() => RockHit?.Invoke();

        void Crash()
        {
            crashTimer = crashDuration;
            Balance = 0f;
            charge = 0f;
            jumpQueued = false;
            body.linearVelocity *= 0.5f;
            Fell?.Invoke();
        }

        void UpdateVisual(float dt)
        {
            if (visual == null) return;
            Vector3 up = Grounded ? GroundNormal : Vector3.up;
            Vector3 fwd = Forward.sqrMagnitude > 0.001f ? Forward : Vector3.forward;
            Quaternion rot = Grounded
                ? Quaternion.LookRotation(fwd, up) * Quaternion.Euler(0f, brakeOffset, 0f)
                : Quaternion.Euler(airPitch, yaw, 0f);
            float wobble = (1f - Balance) * Mathf.Sin(Time.time * 18f) * 12f;
            float fall = Crashed ? 75f : 0f;
            rot *= Quaternion.Euler(0f, 0f, -Lean + wobble + fall);
            visual.rotation = Quaternion.Slerp(visual.rotation, rot, 14f * dt);
        }
    }
}
