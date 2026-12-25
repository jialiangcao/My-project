using Game.Sounds;
using UnityEngine;

namespace Game.Visuals
{
    /// <summary>Something thrown that bounces and comes to rest: a bullet casing, a dropped gun. Only for show.</summary>
    public class FallingProp : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float lifetime = 4f;
        [SerializeField, Range(0f, 1f)] float bounce = 0.35f;
        [Tooltip("Metres from its middle to the floor when lying down.")]
        [SerializeField, Min(0f)] float thickness = 0.01f;

        [Tooltip("Optional. Heard the first time it hits the floor.")]
        [SerializeField] SoundCue landSound;

        Vector3 velocity, spin;
        float age;
        bool isResting, hasLanded;

        public void Throw(Vector3 speed, Vector3 degreesPerSecond)
        {
            velocity = speed;
            spin = degreesPerSecond;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age > lifetime) Destroy(gameObject);
            if (isResting) return;

            velocity += Physics.gravity * Time.deltaTime;
            Vector3 step = velocity * Time.deltaTime;
            transform.Rotate(spin * Time.deltaTime, Space.World);
            if (!Physics.Raycast(transform.position, step, out RaycastHit hit, step.magnitude + thickness,
                                 1, QueryTriggerInteraction.Ignore)) // Layer 0: the map.
            {
                transform.position += step;
                return;
            }

            transform.position = hit.point + hit.normal * thickness;
            if (!hasLanded && landSound != null) landSound.Play(hit.point);
            hasLanded = true;
            velocity = Vector3.Reflect(velocity, hit.normal) * bounce;
            spin *= 0.5f;
            if (velocity.magnitude > 0.7f || hit.normal.y < 0.5f) return;
            isResting = true;
            transform.rotation = Quaternion.FromToRotation(transform.right, hit.normal) * transform.rotation; // Lies on its side.
        }
    }
}
