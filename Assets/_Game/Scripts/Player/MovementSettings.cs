using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Tuning values for movement. A ScriptableObject is a data file: edit
    /// Assets/_Game/Data/Player/MovementSettings.asset in the Inspector, even while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Movement Settings")]
    public class MovementSettings : ScriptableObject
    {
        [Header("Ground")]
        [Tooltip("Top speed in metres per second.")]
        [Min(0f)] public float moveSpeed = 7f;
        [Tooltip("How quickly you reach top speed. Higher is snappier. Time taken = moveSpeed / this.")]
        [Min(0f)] public float groundAcceleration = 45f;
        [Tooltip("How quickly you stop after letting go. Lower means more glide.")]
        [Min(0f)] public float groundDeceleration = 35f;

        [Header("Air")]
        [Tooltip("How much you can steer while airborne. Lower means more commitment to a jump.")]
        [Min(0f)] public float airAcceleration = 20f;
        [Tooltip("Jump height in metres.")]
        [Min(0f)] public float jumpHeight = 1.2f;
        [Tooltip("Downward acceleration. Real gravity is 9.81, but games feel better with more.")]
        [Min(0.01f)] public float gravity = 20f;

        [Header("Jump forgiveness (seconds)")]
        [Tooltip("You can still jump this long after walking off a ledge.")]
        [Min(0f)] public float coyoteTime = 0.1f;
        [Tooltip("A jump pressed this long before landing still counts.")]
        [Min(0f)] public float jumpBufferTime = 0.1f;

        [Header("Slide")]
        [Tooltip("You must be moving at least this fast to start a slide.")]
        [Min(0f)] public float slideMinStartSpeed = 4f;
        [Tooltip("The slide ends when you slow to this speed.")]
        [Min(0f)] public float slideEndSpeed = 2.5f;
        [Tooltip("Speed lost per second while sliding.")]
        [Min(0f)] public float slideFriction = 6f;
        [Tooltip("Jump at least this long into a slide to leave with the speed you entered it with.")]
        [Min(0f)] public float slideJumpMinTime = 0.4f;

        [Header("Timed slide: keeps your momentum after a fall")]
        [Tooltip("Press slide within this many seconds of landing, before or after.")]
        [Min(0f)] public float slideTimingWindow = 0.15f;
        [Tooltip("How long a well-timed slide loses no speed. Normal friction applies afterwards.")]
        [Min(0f)] public float slideMomentumTime = 0.6f;
        [Tooltip("Shorter falls than this don't count, so small bumps can't be used.")]
        [Min(0f)] public float slideMinAirTime = 0.2f;
    }
}
