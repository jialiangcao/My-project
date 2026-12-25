using System;
using Game.Combat;
using Game.Visuals;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Animates the body. An Animator plays recorded running, crouching, jumping, flinching and dying.
    /// On top of that, this turns the legs the way you walk, leans the back with the aim, and puts the
    /// hands on the gun. It works from how the player moves, so nothing extra is sent over the
    /// network. The hitboxes follow the bones, so what you see is what you can hit.
    /// </summary>
    [DefaultExecutionOrder(50)] // After PlayerStance has moved the eyes, and the Animator the bones.
    public class HumanoidBody : MonoBehaviour
    {
        /// <summary>A hitbox that starts at one bone and points at another.</summary>
        [Serializable]
        public struct Part
        {
            public Transform hitbox, from, to;
        }

        static readonly int Speed = Animator.StringToHash("Speed"), Playback = Animator.StringToHash("Playback"),
            Crouch = Animator.StringToHash("Crouch"), InAir = Animator.StringToHash("InAir"),
            Dead = Animator.StringToHash("Dead"), Hurt = Animator.StringToHash("Hurt");

        const float CrouchDepth = 0.74f; // How far the crouching animation lowers the head, in metres.
        const float StanceTurn = 38f; // The chest turns sideways, to hold the gun with both hands.

        [SerializeField] PlayerStance stance;
        [SerializeField] PlayerLook look;
        [SerializeField] Animator animator;
        [Tooltip("Holds the model. Turned the way the legs run.")]
        [SerializeField] Transform model;
        [SerializeField] GunView gun;
        [Tooltip("Where the wrists go. Forward is where the fingers point, up is the back of the hand.")]
        [SerializeField] Transform leftGrip, rightGrip;
        [Tooltip("Lowest first.")]
        [SerializeField] Transform[] spine;
        [SerializeField] Transform head;
        [Tooltip("Upper arm, forearm, hand, then the first bones of the index, middle and little finger.")]
        [SerializeField] Transform[] left, right;
        [Tooltip("How the fingers close around the gun.")]
        [SerializeField] HandPose leftPose, rightPose;
        [SerializeField] Part[] parts;
        [Tooltip("Resized to cover the body.")]
        [SerializeField] Transform shieldShell;

        Health health;
        StatusEffects status;
        ArmRig leftArm, rightArm;
        Quaternion headOffset;
        Vector3 lastPosition;
        Vector3 velocity; // Smoothed, in the body's own directions. Metres per second.
        float legTurn;
        float airTime;
        bool isAlive = true;

        void Awake()
        {
            health = GetComponentInParent<Health>();
            status = GetComponentInParent<StatusEffects>();
            // Nothing has moved yet, so this is still the T-pose.
            headOffset = Quaternion.Inverse(model.rotation) * head.rotation;
            leftArm = new ArmRig(left[0], left[1], left[2], left[3], left[4], left[5], true, leftPose);
            rightArm = new ArmRig(right[0], right[1], right[2], right[3], right[4], right[5], false, rightPose);
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            health.Changed += OnHealthChanged;
        }

        void OnDisable() => health.Changed -= OnHealthChanged;

        void OnHealthChanged(int before, int after)
        {
            if (after > 0 && after < before) animator.SetTrigger(Hurt);
        }

        /// <summary>Dead bodies fall over and stay until the next round.</summary>
        public void SetAlive(bool alive)
        {
            isAlive = alive;
            animator.SetBool(Dead, !alive);
            model.localPosition = Vector3.zero;
            if (!alive && Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 20f, 1,
                                          QueryTriggerInteraction.Ignore)) // Killed in the air. Layer 0 is the map.
                model.position = floor.point;
        }

        void LateUpdate()
        {
            MeasureMovement();
            animator.speed = status.Has(StatusType.Frozen) ? 0f : 1f;
            if (isAlive)
            {
                TurnLegs();
                LeanBack();
                ArmRig.Hold(leftArm, rightArm, leftGrip, rightGrip, gun, transform);
            }

            foreach (Part part in parts)
                part.hitbox.SetPositionAndRotation(part.from.position,
                    Quaternion.LookRotation(part.to.position - part.from.position, transform.forward));

            float height = 1.98f - stance.Drop;
            shieldShell.position = transform.position + Vector3.up * (height * 0.5f);
            shieldShell.localScale = new Vector3(1.35f, height * 0.56f, 1.35f); // Unity's capsule is 2 tall.
        }

        void MeasureMovement()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            if (moved.magnitude > 2f) moved = Vector3.zero; // Teleported to a spawn point.

            Vector3 now = Quaternion.Inverse(transform.rotation) * (moved / dt);
            velocity = Vector3.Lerp(velocity, now, 1f - Mathf.Exp(-15f * dt));
            airTime = Mathf.Abs(velocity.y) > 1.2f ? airTime + dt : 0f; // Stairs also move you up, but only briefly.

            animator.SetFloat(Speed, new Vector2(velocity.x, velocity.z).magnitude);
            animator.SetFloat(Crouch, stance.Drop / CrouchDepth); // Only as deep as the camera goes.
            animator.SetBool(InAir, airTime > 0.08f);
        }

        /// <summary>There is only a forward run. Sideways, the hips turn; backwards, it plays in reverse.</summary>
        void TurnLegs()
        {
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            float target = 0f;
            bool isBackwards = false;
            if (speed > 0.4f)
            {
                float angle = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                isBackwards = Mathf.Abs(angle) > 100f;
                target = isBackwards ? Mathf.DeltaAngle(180f, angle) : angle;
            }
            animator.SetFloat(Playback, isBackwards ? -1f : 1f);
            legTurn = Mathf.Lerp(legTurn, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            model.localRotation = Quaternion.Euler(0f, legTurn, 0f);
        }

        void LeanBack()
        {
            // Turning the hips also turned everything above them, so turn it back.
            float daze = status.Has(StatusType.Stun) ? 1f : 0f;
            float yaw = (StanceTurn - legTurn) / spine.Length;
            float pitch = (look.Pitch * 0.55f + daze * 28f) / spine.Length;
            Quaternion turn = Quaternion.AngleAxis(pitch, transform.right) * Quaternion.AngleAxis(yaw, transform.up);
            foreach (Transform bone in spine) bone.rotation = turn * bone.rotation;

            float roll = daze * Mathf.Sin(Time.time * 5f) * 18f;
            head.rotation = transform.rotation * Quaternion.Euler(look.Pitch * 0.8f + daze * 30f, 0f, roll) * headOffset;
        }
    }
}
