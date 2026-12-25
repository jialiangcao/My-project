using Game.Combat;
using Game.UI;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Shakes your view, and drops it to the floor when you die. It only moves the camera, never the
    /// aim, which is on the camera's parent. "Reduce flashing" also makes it gentler.
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        const float Degrees = 5f;
        static CameraShake yours;

        Health health;
        float strength;
        float fallen;

        void Awake() => health = GetComponentInParent<Health>();
        void OnEnable() => yours = this;

        /// <summary>Weaker further away. Does nothing if you have no camera yet.</summary>
        public static void At(Vector3 position, float amount, float range)
        {
            if (yours == null) return;
            float distance = Vector3.Distance(position, yours.transform.position);
            Add(amount * Mathf.Clamp01(1f - distance / range));
        }

        public static void Add(float amount)
        {
            if (yours != null) yours.strength = Mathf.Clamp01(yours.strength + amount * ComfortSettings.FlashStrength);
        }

        void LateUpdate()
        {
            strength = Mathf.MoveTowards(strength, 0f, 1.6f * Time.deltaTime);
            float angle = strength * strength * Degrees;
            float time = Time.time * 22f;
            var shaken = new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(time, 9f) - 0.5f,
                                     Mathf.PerlinNoise(time, 5f) - 0.5f) * (2f * angle);

            fallen = health.IsAlive ? 0f : Mathf.MoveTowards(fallen, 1f, Time.deltaTime / 0.8f);
            float drop = fallen * fallen; // Faster and faster, like a real fall.
            transform.localRotation = Quaternion.Euler(shaken + new Vector3(0f, 0f, 55f * drop));
            transform.position = transform.parent.position + Vector3.down * (1.45f * drop);
        }
    }
}
