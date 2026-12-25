using Game.Combat;
using Game.Sounds;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// The sounds a body makes: running, jumping, landing, pain and death. Like HumanoidBody it works
    /// from how the player moves, so nothing extra is sent over the network. Walking (Shift) and
    /// crouching are silent, as in Counter-Strike.
    /// </summary>
    [RequireComponent(typeof(NetworkPlayer), typeof(Health), typeof(StatusEffects))]
    public class PlayerSounds : MonoBehaviour
    {
        const int MapLayers = 1; // Layer 0.

        [SerializeField] SoundCue step, jump, land, hurt, death, bodyFall, raiseGun;
        [Tooltip("Only you hear it, while you can't see.")]
        [SerializeField] SoundCue blinded;
        [Tooltip("Metres per second. Moving slower than this is silent.")]
        [SerializeField, Min(0f)] float quietSpeed = 3.4f;
        [Tooltip("Metres between footsteps.")]
        [SerializeField, Min(0.5f)] float stride = 1.8f;
        [Tooltip("Seconds between cries of pain, however fast the hits come.")]
        [SerializeField, Min(0f)] float hurtPause = 0.6f;

        NetworkPlayer player;
        Health health;
        StatusEffects status;
        Vector3 lastPosition;
        float speed, fallSpeed, airTime, sinceStep, nextHurt;
        bool wasOnGround = true, wasBlind;

        void Awake()
        {
            player = GetComponent<NetworkPlayer>();
            health = GetComponent<Health>();
            status = GetComponent<StatusEffects>();
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            health.Changed += OnHealthChanged;
        }

        void OnDisable() => health.Changed -= OnHealthChanged;

        void OnHealthChanged(int before, int after)
        {
            if (after <= 0 && before > 0)
            {
                death.Play(player.Chest);
                bodyFall.Play(transform.position);
            }
            else if (before <= 0 && after > 0) raiseGun.PlayOn(transform);
            else if (after < before && Time.time >= nextHurt)
            {
                nextHurt = Time.time + hurtPause;
                hurt.PlayOn(transform);
            }
        }

        void Update()
        {
            bool isBlind = status.Has(StatusType.Blind);
            if (isBlind && !wasBlind && player.IsYou) blinded.Play();
            wasBlind = isBlind;

            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            if (!health.IsAlive || moved.magnitude > 2f) // Or teleported to a spawn point.
            {
                speed = airTime = fallSpeed = 0f;
                wasOnGround = true;
                return;
            }

            float up = moved.y / dt;
            moved.y = 0f;
            speed = Mathf.Lerp(speed, moved.magnitude / dt, 1f - Mathf.Exp(-15f * dt));

            bool onGround = Physics.CheckSphere(transform.position + Vector3.up * 0.2f, 0.3f, MapLayers, QueryTriggerInteraction.Ignore);
            if (!onGround)
            {
                if (wasOnGround && up > 2f && !status.Has(StatusType.Pulled)) jump.Play(transform.position);
                airTime += dt;
                fallSpeed = Mathf.Max(fallSpeed, -up);
            }
            else
            {
                if (!wasOnGround && airTime > 0.2f && fallSpeed > 2f)
                {
                    land.Play(transform.position, Mathf.Clamp(fallSpeed / 8f, 0.4f, 1f));
                    sinceStep = 0f;
                }
                airTime = fallSpeed = 0f;
                TakeSteps(moved.magnitude);
            }
            wasOnGround = onGround;
        }

        void TakeSteps(float distance)
        {
            if (speed < quietSpeed || status.Has(StatusType.Pulled))
            {
                sinceStep = stride * 0.5f; // The first step comes soon after setting off.
                return;
            }
            sinceStep += distance;
            if (sinceStep < stride) return;
            sinceStep -= stride;
            step.Play(transform.position);
        }
    }
}
