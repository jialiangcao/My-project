using Game.Combat;
using Game.Player;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Moves the gun as if someone is really holding it: it bobs while walking, lags behind when you
    /// turn, kicks when fired, tilts away while casting and is raised at the start of a round. The
    /// hands follow it. The aim doesn't come from here, so none of this affects where shots go.
    /// </summary>
    [DefaultExecutionOrder(40)] // Before the arms, which reach for wherever it ends up.
    public class GunView : MonoBehaviour
    {
        const float CastTime = 0.55f;

        [Tooltip("Slides back with every shot.")]
        [SerializeField] Transform bolt;
        [Tooltip("Where the left hand goes when using an ability.")]
        [SerializeField] Transform castPoint;
        [SerializeField, Min(0f)] float boltTravel = 0.075f;
        [Tooltip("The model, copied and dropped on the floor when its owner dies.")]
        [SerializeField] GameObject model;
        [SerializeField] FallingProp droppedPrefab;

        StatusEffects status;
        PlayerLook look;
        Transform owner;
        Vector3 restPosition, boltRest, lastPosition;
        Vector2 lag;
        float lastYaw, lastPitch, speed, bobPhase, kick, kickTilt, boltBack, castLeft, lowered;

        /// <summary>0 when the left hand is on the gun, 1 when it is fully raised to cast.</summary>
        public float CastAmount { get; private set; }
        public Transform CastPoint => castPoint;

        void Awake()
        {
            status = GetComponentInParent<StatusEffects>();
            look = GetComponentInParent<PlayerLook>();
            owner = status.transform;
            restPosition = transform.localPosition;
            boltRest = bolt.localPosition;
        }

        void OnEnable()
        {
            lowered = 1f; // Raises it.
            castLeft = kick = boltBack = 0f;
            lastPosition = owner.position;
            lastYaw = owner.eulerAngles.y;
        }

        public void Kick()
        {
            kick = 1f;
            kickTilt = Random.Range(-1f, 1f);
            boltBack = 1f;
        }

        public void Cast() => castLeft = CastTime;

        /// <summary>Call before hiding the gun.</summary>
        public void Drop()
        {
            FallingProp dropped = Instantiate(droppedPrefab, transform.position, transform.rotation);
            Instantiate(model, dropped.transform, false);
            dropped.Throw(owner.forward * 1.2f + Vector3.up * 1.5f, new Vector3(60f, 140f, 90f));
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Measure(dt);

            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-13f * dt));
            boltBack = Mathf.MoveTowards(boltBack, 0f, dt / 0.09f);
            bolt.localPosition = boltRest + Vector3.back * (boltTravel * Mathf.Sin(boltBack * Mathf.PI));

            castLeft = Mathf.Max(0f, castLeft - dt);
            float through = 1f - castLeft / CastTime;
            CastAmount = castLeft > 0f ? Mathf.Clamp01(Mathf.Sin(through * Mathf.PI) * 1.6f) : 0f;

            float droop = status.CanAct ? 0f : status.Has(StatusType.Stun) ? 0.55f : 0f;
            lowered = Mathf.MoveTowards(lowered, droop, dt / 0.3f);

            float walk = Mathf.Clamp01(speed / 6f);
            float breathe = Mathf.Sin(Time.time * 1.6f) * 0.002f;
            var bob = new Vector3(Mathf.Cos(bobPhase) * 0.011f, -Mathf.Abs(Mathf.Sin(bobPhase)) * 0.014f, 0f) * walk;
            var sway = new Vector3(lag.x, lag.y) * -0.0022f;

            transform.localPosition = restPosition + bob + sway
                + new Vector3(0f, breathe - lowered * 0.28f + kick * 0.012f, -kick * 0.055f - lowered * 0.05f)
                + new Vector3(0.05f, -0.03f, 0f) * CastAmount;
            transform.localRotation = Quaternion.Euler(-kick * 4.5f + lowered * 48f + lag.y * 0.35f + CastAmount * 7f,
                                                       -lag.x * 0.45f + CastAmount * 5f,
                                                       kickTilt * kick * 3f - lag.x * 0.5f - CastAmount * 14f
                                                       + Mathf.Cos(bobPhase) * walk * 1.2f);
        }

        void Measure(float dt)
        {
            Vector3 moved = owner.position - lastPosition;
            lastPosition = owner.position;
            moved.y = 0f;
            float now = moved.magnitude > 2f ? 0f : moved.magnitude / dt;
            speed = Mathf.Lerp(speed, now, 1f - Mathf.Exp(-10f * dt));
            bobPhase += speed * 1.75f * dt;

            float yaw = owner.eulerAngles.y;
            var turned = new Vector2(Mathf.DeltaAngle(lastYaw, yaw), look.Pitch - lastPitch);
            lastYaw = yaw;
            lastPitch = look.Pitch;
            lag = Vector2.ClampMagnitude(Vector2.Lerp(lag + turned * 0.35f, Vector2.zero, 1f - Mathf.Exp(-11f * dt)), 9f);
        }
    }
}
