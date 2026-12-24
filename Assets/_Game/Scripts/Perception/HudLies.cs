using UnityEngine;

namespace Game.Perception
{
    /// <summary>
    /// Decides what numbers the display shows. Normally the truth. On a lying drug, a wrong but
    /// believable number that changes every so often. The real values are never touched.
    /// </summary>
    [RequireComponent(typeof(PerceptionController))]
    public class HudLies : MonoBehaviour
    {
        PerceptionController perception;
        int healthOffset;
        int ammoOffset;
        float nextLieTime;

        void Awake() => perception = GetComponent<PerceptionController>();

        void Update()
        {
            if (!perception.IsHudLying || Time.time < nextLieTime) return;

            PerceptionSettings settings = perception.Settings;
            healthOffset = RandomError(settings.healthError);
            ammoOffset = RandomError(settings.ammoError);
            nextLieTime = Time.time + Random.Range(settings.lieDuration.x, settings.lieDuration.y);
        }

        /// <summary>Never shows 0 for a living player: that would give the lie away.</summary>
        public int HealthToShow(int real, int max) =>
            perception.IsHudLying && real > 0 ? Lie(real, healthOffset, 1, max) : real;

        public int AmmoToShow(int real, int max) =>
            perception.IsHudLying ? Lie(real, ammoOffset, 0, max) : real;

        static int RandomError(Vector2Int range)
        {
            int size = Random.Range(range.x, range.y + 1);
            return Random.value < 0.5f ? -size : size;
        }

        /// <summary>If the error would leave the possible range, err the other way instead.</summary>
        static int Lie(int real, int offset, int min, int max)
        {
            int shown = real + offset;
            if (shown < min || shown > max) shown = real - offset;
            return Mathf.Clamp(shown, min, max);
        }
    }
}
