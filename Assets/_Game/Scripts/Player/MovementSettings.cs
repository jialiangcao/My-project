using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Movement numbers, in Counter-Strike's own units so you can compare them with CS2's console
    /// settings (named in each tooltip). 1 unit is an inch, 2.54 cm, so 215 is 5.5 metres per second.
    /// Edit Data/Player/MovementSettings.asset, even while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Movement Settings")]
    public class MovementSettings : ScriptableObject
    {
        public const float MetresPerUnit = 0.0254f;

        [Header("Speed (units per second)")]
        [Tooltip("CS2: AK-47 215, M4 225, knife 250.")]
        [Min(1f)] public float runSpeed = 215f;
        [Tooltip("Holding walk: this fraction of run speed.")]
        [Range(0.05f, 1f)] public float walkFraction = 0.52f;
        [Tooltip("Crouched: this fraction of run speed.")]
        [Range(0.05f, 1f)] public float crouchFraction = 0.34f;

        [Header("Ground")]
        [Tooltip("sv_accelerate. How hard you push towards the speed you want.")]
        [Min(0f)] public float accelerate = 5.5f;
        [Tooltip("sv_friction. The fraction of your speed lost per second. Always on, even while running.")]
        [Min(0f)] public float friction = 5.2f;
        [Tooltip("sv_stopspeed. Below this, friction stops weakening, so you stop instead of drifting.")]
        [Min(0f)] public float stopSpeed = 80f;

        [Header("Air")]
        [Tooltip("sv_airaccelerate.")]
        [Min(0f)] public float airAccelerate = 12f;
        [Tooltip("sv_air_max_wishspeed. The keys can only push you to this speed in the air. Turning while you strafe gets around it, which is what air strafing is.")]
        [Min(0f)] public float airMaxWishSpeed = 30f;
        [Tooltip("sv_jump_impulse. Upward speed of a jump. 302 peaks at 57 units, 1.45 metres.")]
        [Min(0f)] public float jumpImpulse = 301.99338f;
        [Tooltip("sv_gravity.")]
        [Min(1f)] public float gravity = 800f;
        [Tooltip("A jump cuts your speed to this many times run speed, so chained jumps can't build up endlessly.")]
        [Min(1f)] public float bunnyHopLimit = 1.1f;
    }
}
