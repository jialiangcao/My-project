using UnityEngine;

namespace Game.Bots
{
    /// <summary>How good the bot is. Edit Data/Bots/Bot.asset, even while playing.</summary>
    [CreateAssetMenu(menuName = "Game/Bot Settings")]
    public class BotSettings : ScriptableObject
    {
        [Header("Seeing")]
        [Tooltip("How wide it can see, in degrees. Being shot makes it notice you from any side.")]
        [Range(10f, 360f)] public float viewAngle = 150f;
        [Tooltip("Seconds between seeing you and shooting.")]
        [Min(0f)] public float reactionTime = 0.5f;

        [Header("Shooting")]
        [Tooltip("How far off its aim wanders, in degrees. Higher is easier to fight.")]
        [Range(0f, 20f)] public float aimError = 5f;
        [Tooltip("Degrees per second.")]
        [Min(1f)] public float turnSpeed = 220f;
        [Tooltip("Shortest and longest burst of fire, in seconds.")]
        public Vector2 burstTime = new(0.3f, 0.8f);
        [Tooltip("Shortest and longest pause between bursts, in seconds.")]
        public Vector2 pauseTime = new(0.3f, 0.8f);

        [Header("Moving")]
        [Tooltip("The distance it tries to keep while fighting, in metres.")]
        [Min(1f)] public float preferredDistance = 7f;
        [Tooltip("Shortest and longest time before it changes strafe direction, in seconds.")]
        public Vector2 strafeTime = new(0.5f, 1.4f);
        [Tooltip("Chance of jumping each time it changes direction.")]
        [Range(0f, 1f)] public float jumpChance = 0.2f;

        [Tooltip("When it can't see you: how often it heads for your rough area, instead of a random spot.")]
        [Range(0f, 1f)] public float huntChance = 0.65f;
        [Tooltip("How far off its guess of your position can be, in metres.")]
        [Min(0f)] public float huntError = 5f;

        [Header("Abilities")]
        public bool usesAbilities = true;
        [Tooltip("Shortest and longest wait between using two abilities, in seconds.")]
        public Vector2 abilityPause = new(1.5f, 4f);
        [Tooltip("Heals at this much health or less.")]
        [Range(0, 100)] public int healBelow = 70;
        [Tooltip("Freezes itself to heal at this much health or less.")]
        [Range(0, 100)] public int iceBoxBelow = 40;
    }
}
