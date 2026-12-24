using Game.Drugs;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Moves the body: walking, jumping, sliding and falling. Uses Unity's CharacterController, which
    /// handles walls, slopes and steps but leaves speed and gravity to us.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader), typeof(PlayerStats))]
    public class PlayerMotor : MonoBehaviour
    {
        // Minimum downward push that keeps the controller touching the ground.
        const float GroundStickSpeed = 2f;

        [SerializeField] MovementSettings settings;

        CharacterController controller;
        PlayerInputReader input;
        PlayerStats stats;

        Vector3 horizontalVelocity;
        float verticalVelocity;
        float timeSinceGrounded = float.PositiveInfinity;
        float timeSinceJumpPressed = float.PositiveInfinity;

        float airTime;
        float timeSinceLanding = float.PositiveInfinity;
        float timeSinceSlidePressed = float.PositiveInfinity;
        bool slideQueued;          // Slide was pressed, and is waiting for a chance to start.
        float momentumTimeLeft;    // While above zero, the slide loses no speed.
        float slideTime;           // How long the current slide has lasted.
        float slideEntrySpeed;     // How fast we were going when it started.
        float airSpeedLimit = float.PositiveInfinity; // Set by a slide jump, cleared on landing.
        bool keepAirMomentum;      // After a slide jump, letting go of the keys doesn't slow you.

        public bool IsGrounded => controller.isGrounded;
        public bool IsSliding { get; private set; }

        /// <summary>True during the part of a well-timed slide that loses no speed.</summary>
        public bool IsKeepingMomentum => IsSliding && momentumTimeLeft > 0f;

        /// <summary>Speed along the ground, in metres per second.</summary>
        public float HorizontalSpeed => horizontalVelocity.magnitude;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            stats = GetComponent<PlayerStats>();
        }

        void OnDisable()
        {
            // Switched off on death. Forget everything, so you don't respawn still moving.
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            airTime = 0f;
            IsSliding = slideQueued = keepAirMomentum = false;
            airSpeedLimit = timeSinceGrounded = timeSinceJumpPressed = float.PositiveInfinity;
            timeSinceLanding = timeSinceSlidePressed = float.PositiveInfinity;
        }

        void Update()
        {
            // Seconds since the last frame. Scaling by it keeps speed the same at any frame rate.
            float dt = Time.deltaTime;
            bool wasGrounded = IsGrounded;

            UpdateGroundState(dt);
            UpdateSlideState(dt);
            if (IsSliding) ApplySlideFriction(dt);
            else ApplyRunning(dt);
            TryJump(dt);

            // Average the speed before and after gravity, so jump height ignores frame rate.
            float startVertical = verticalVelocity;
            verticalVelocity -= settings.gravity * dt;
            float averageVertical = (startVertical + verticalVelocity) * 0.5f;

            CollisionFlags hits = controller.Move((horizontalVelocity + Vector3.up * averageVertical) * dt);

            if ((hits & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
                verticalVelocity = 0f; // Bumped a ceiling: start falling now.

            if (wasGrounded && !IsGrounded && verticalVelocity <= 0f)
                SnapToGround(HorizontalSpeed * dt);

            if (IsSliding && (hits & CollisionFlags.Sides) != 0)
                LoseSpeedIntoWall();
        }

        /// <summary>Tracks how long we've been on the ground or in the air.</summary>
        void UpdateGroundState(float dt)
        {
            if (IsGrounded && verticalVelocity <= 0f)
            {
                bool justLanded = airTime >= settings.slideMinAirTime;
                timeSinceLanding = justLanded ? 0f : timeSinceLanding + dt;
                airTime = 0f;
                airSpeedLimit = float.PositiveInfinity;
                keepAirMomentum = false;
                timeSinceGrounded = 0f;
                verticalVelocity = -GroundStickSpeed;
            }
            else
            {
                // Walking off a ledge: drop the ground push so the fall starts from zero.
                if (timeSinceGrounded == 0f && verticalVelocity < 0f)
                    verticalVelocity = 0f;
                timeSinceGrounded += dt;
                timeSinceLanding = float.PositiveInfinity;
                airTime += dt;
            }
        }

        /// <summary>Decides whether a slide starts, continues or ends.</summary>
        void UpdateSlideState(float dt)
        {
            timeSinceSlidePressed = input.SlidePressed ? 0f : timeSinceSlidePressed + dt;
            if (input.SlidePressed) slideQueued = true;
            if (!input.SlideHeld) slideQueued = false;

            if (IsSliding)
            {
                momentumTimeLeft -= dt;
                slideTime += dt;
                if (!input.SlideHeld || !IsGrounded || HorizontalSpeed <= settings.slideEndSpeed)
                    IsSliding = false;
                return;
            }

            // Pressed in the air: stay queued until we land.
            if (!slideQueued || !IsGrounded) return;

            slideQueued = false; // Each slide needs a new press.
            if (HorizontalSpeed < settings.slideMinStartSpeed) return;

            IsSliding = true;
            slideTime = 0f;
            slideEntrySpeed = HorizontalSpeed;

            // Well timed means the press and the landing happened close together, in either order.
            bool wellTimed = timeSinceSlidePressed <= settings.slideTimingWindow
                          && timeSinceLanding <= settings.slideTimingWindow;
            momentumTimeLeft = wellTimed ? settings.slideMomentumTime : 0f;
        }

        /// <summary>A slide can't be steered. It only slows down, unless it was well timed.</summary>
        void ApplySlideFriction(float dt)
        {
            if (IsKeepingMomentum) return;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, settings.slideFriction * dt);
        }

        /// <summary>Sliding into a wall stops you, or turns you along it, instead of pushing on.</summary>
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

        void ApplyRunning(float dt)
        {
            // Turn "forward" on the keyboard into the direction the body is facing.
            Vector3 direction = transform.right * input.Move.x + transform.forward * input.Move.y;
            bool isStopping = input.Move == Vector2.zero;
            if (isStopping && !IsGrounded && keepAirMomentum) return;

            float topSpeed = settings.moveSpeed * stats.Get(Stat.MoveSpeed);
            Vector3 target = direction * Mathf.Min(topSpeed, airSpeedLimit);
            float acceleration = !IsGrounded ? settings.airAcceleration
                               : isStopping ? settings.groundDeceleration
                               : settings.groundAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, target, acceleration * dt);
        }

        void TryJump(float dt)
        {
            timeSinceJumpPressed = input.JumpPressed ? 0f : timeSinceJumpPressed + dt;

            bool canJump = timeSinceGrounded <= settings.coyoteTime;
            bool wantsJump = timeSinceJumpPressed <= settings.jumpBufferTime;
            if (!canJump || !wantsJump) return;

            if (IsSliding) JumpOutOfSlide();

            // Physics: the launch speed that peaks at exactly this height.
            float height = settings.jumpHeight * stats.Get(Stat.JumpHeight);
            verticalVelocity = Mathf.Sqrt(2f * settings.gravity * height);
            timeSinceGrounded = timeSinceJumpPressed = float.PositiveInfinity; // One jump per press.
        }

        /// <summary>
        /// Late in the slide you get back the speed you entered with. Too early, and you leave with
        /// only what friction has left you, and can't regain it until you land.
        /// </summary>
        void JumpOutOfSlide()
        {
            if (slideTime >= settings.slideJumpMinTime)
                horizontalVelocity = horizontalVelocity.normalized * slideEntrySpeed;

            airSpeedLimit = HorizontalSpeed;
            keepAirMomentum = true;
            IsSliding = false;
        }
    }
}
