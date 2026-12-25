using Game.Combat;
using Game.Player;
using Game.Visuals;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>
    /// The storm's lightning. It strikes once per second, as often as the storm hurts: whoever is
    /// standing in it, or a random spot. Only for show; GroundZone deals the damage.
    /// </summary>
    public class StormEffect : MonoBehaviour
    {
        [SerializeField] GroundZone zone;
        [SerializeField] Lightning bolt;
        [Tooltip("Short sparks between the clouds.")]
        [SerializeField] Lightning flicker;
        [SerializeField] OneShotEffect impact;
        [SerializeField, Min(1f)] float cloudHeight = 3.5f;

        float nextStrike, nextFlicker;

        void OnEnable()
        {
            nextStrike = Time.time + 0.9f;
            nextFlicker = Time.time + 0.4f;
        }

        void Update()
        {
            if (!zone.IsSpawned) return;
            float radius = zone.transform.localScale.x;
            Vector3 center = zone.transform.position;

            if (Time.time >= nextStrike)
            {
                nextStrike += 1f;
                Vector3 ground = FindVictim(center, radius) ?? center + Flat(Random.insideUnitCircle * (radius * 0.85f));
                bolt.Strike(ground + Vector3.up * cloudHeight + Flat(Random.insideUnitCircle * 0.8f), ground);
                impact.Spawn(ground, Quaternion.LookRotation(Vector3.up));
            }
            if (Time.time >= nextFlicker)
            {
                nextFlicker = Time.time + Random.Range(0.3f, 0.9f);
                Vector3 cloud = center + Vector3.up * cloudHeight;
                flicker.Strike(cloud + Flat(Random.insideUnitCircle * radius), cloud + Flat(Random.insideUnitCircle * radius));
            }
        }

        Vector3? FindVictim(Vector3 center, float radius)
        {
            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                if (player.NetworkObjectId == zone.CasterId || !player.Health.IsAlive) continue;
                Vector3 offset = player.transform.position - center;
                if (new Vector2(offset.x, offset.z).magnitude <= radius && Mathf.Abs(offset.y) < 3f) return player.transform.position;
            }
            return null;
        }

        static Vector3 Flat(Vector2 point) => new(point.x, 0f, point.y);
    }
}
