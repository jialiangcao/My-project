using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Moves the body the way Counter-Strike does. Each step on the ground, friction takes away part
    /// of your speed, then the keys push you towards the speed you want. So stopping takes a moment,
    /// and tapping the opposite key stops you faster (counter-strafing).
    /// Uses Unity's CharacterController, which handles walls, slopes and steps.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(StatusEffects), typeof(PlayerStance))]
    public class PlayerMotor : MonoBehaviour
    {
        // CS2 works out speed 64 times a second. Doing the same, instead of once per frame, gives
        // everyone the same movement at any frame rate. Position still updates every frame.
        const float Step = 1f / 64f;
        const float MaxFrameTime = 0.1f;

        // Minimum downward push that keeps the controller touching the ground.
        const float GroundStickSpeed = 2f;

        // While pulled by a chain.
        const float LedgeClearance = 1.3f; // Climbs this far above their feet, to get over crates and tombs.
        const float ClimbFraction = 0.4f;  // Of the pull speed.

        [SerializeField] MovementSettings settings;

        CharacterController controller;
        PlayerControls input;
        StatusEffects effects;
        PlayerStance stance;

        // Metres per second.
        Vector3 horizontalVelocity;
        float verticalVelocity;
        float unusedTime;
        bool wasOnGround;
        bool wasPulled;
        bool hitWall; // In the last move.
        bool isClimbing;

        public bool IsGrounded => controller.isGrounded;

        /// <summary>Speed along the ground, in metres per second.</summary>
        public float HorizontalSpeed => horizontalVelocity.magnitude;

        float RunSpeed => settings.runSpeed * MovementSettings.MetresPerUnit;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerControls>();
            effects = GetComponent<StatusEffects>();
            stance = GetComponent<PlayerStance>();
        }

        void OnDisable()
        {
            // Switched off on death and between rounds. Forget everything, so you don't start moving.
            horizontalVelocity = Vector3.zero;
            verticalVelocity = unusedTime = 0f;
            wasOnGround = wasPulled = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool onGround = IsGrounded && verticalVelocity <= 0f;
            if (onGround) verticalVelocity = -GroundStickSpeed;
            else if (wasOnGround && verticalVelocity < 0f) verticalVelocity = 0f; // Walked off a ledge.

            // Jump before friction, so a jump on the exact frame you land keeps your speed.
            if (onGround && input.JumpPressed && effects.CanMove)
            {
                Jump();
                onGround = false;
            }
            wasOnGround = onGround;

            Transform pull = effects.GetPull(out float pullSpeed);
            if (pull == null) StopClimbing();
            if (!effects.CanMove) horizontalVelocity = Vector3.zero;
            else if (pull != null) PullTowards(pull.position, pullSpeed);
            else
            {
                if (wasPulled) horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, RunSpeed);
                unusedTime += Mathf.Min(dt, MaxFrameTime);
                for (; unusedTime >= Step; unusedTime -= Step) UpdateSpeed(onGround);
            }
            wasPulled = pull != null;

            Move(dt, onGround);
        }

        // ---------------------------------------------------------------- Speed

        void UpdateSpeed(bool onGround)
        {
            // Turn "forward" on the keyboard into the direction the body is facing.
            Vector3 wish = transform.right * input.Move.x + transform.forward * input.Move.y;
            Vector3 direction = wish.normalized;
            float wishSpeed = wish.magnitude * RunSpeed * SpeedFraction();

            if (onGround)
            {
                ApplyFriction();
                Accelerate(direction, wishSpeed, settings.accelerate * RunSpeed);
            }
            else
            {
                float limit = settings.airMaxWishSpeed * MovementSettings.MetresPerUnit;
                Accelerate(direction, Mathf.Min(wishSpeed, limit), settings.airAccelerate * wishSpeed);
            }
        }

        /// <summary>A chain replaces your own movement until you arrive.</summary>
        void PullTowards(Vector3 target, float speed)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            horizontalVelocity = direction.normalized * speed;

            // Blocked by the ledge they are on, or something low in between: go up it.
            bool isBelow = transform.position.y < target.y + LedgeClearance;
            if (hitWall && isBelow)
            {
                verticalVelocity = speed * ClimbFraction;
                isClimbing = true;
            }
            else StopClimbing();
        }

        /// <summary>Without this, the climb would throw you into the air.</summary>
        void StopClimbing()
        {
            if (isClimbing) verticalVelocity = Mathf.Min(verticalVelocity, 0f);
            isClimbing = false;
        }

        float SpeedFraction() =>
            stance.IsCrouched ? settings.crouchFraction : input.WalkHeld ? settings.walkFraction : 1f;

        /// <summary>speed -= max(speed, stopSpeed) * friction * time</summary>
        void ApplyFriction()
        {
            float stopSpeed = settings.stopSpeed * MovementSettings.MetresPerUnit;
            float drop = Mathf.Max(HorizontalSpeed, stopSpeed) * settings.friction * Step;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, drop);
        }

        /// <summary>
        /// Adds speed in one direction, but never past wishSpeed in that direction. Speed you already
        /// have in other directions isn't counted, which is why turning in the air can gain speed.
        /// </summary>
        void Accelerate(Vector3 direction, float wishSpeed, float acceleration)
        {
            float missing = wishSpeed - Vector3.Dot(horizontalVelocity, direction);
            if (missing > 0f) horizontalVelocity += direction * Mathf.Min(acceleration * Step, missing);
        }

        void Jump()
        {
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, RunSpeed * settings.bunnyHopLimit);
            verticalVelocity = settings.jumpImpulse * MovementSettings.MetresPerUnit;
        }

        // ---------------------------------------------------------------- Position

        void Move(float dt, bool onGround)
        {
            // Average the speed before and after gravity, so jump height ignores frame rate.
            float startVertical = verticalVelocity;
            verticalVelocity -= settings.gravity * MovementSettings.MetresPerUnit * dt;
            float averageVertical = (startVertical + verticalVelocity) * 0.5f;

            CollisionFlags hits = controller.Move((horizontalVelocity + Vector3.up * averageVertical) * dt);

            if ((hits & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f; // Bumped a ceiling: start falling now.

            hitWall = (hits & CollisionFlags.Sides) != 0;
            if (hitWall) LoseSpeedIntoWall();

            if (onGround && !IsGrounded && verticalVelocity <= 0f) SnapToGround(HorizontalSpeed * dt);
        }

        /// <summary>Running into a wall stops you, or turns you along it.</summary>
        void LoseSpeedIntoWall()
        {
            Vector3 actual = controller.velocity;
            actual.y = 0f;
            horizontalVelocity = Vector3.ClampMagnitude(actual, HorizontalSpeed);
        }

        /// <summary>
        /// Running down a ramp, each frame's step leaves you slightly above it. If there is ground
        /// just below, drop onto it. At a ledge there isn't, so you fall normally.
        /// </summary>
        void SnapToGround(float maxDrop)
        {
            float radius = controller.radius;
            Vector3 feetSphere = transform.position + Vector3.up * (radius + controller.skinWidth);
            float distance = maxDrop + controller.skinWidth * 2f;

            if (Physics.SphereCast(feetSphere, radius, Vector3.down, out _, distance,
                                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                controller.Move(Vector3.down * distance);
        }
    }
}
