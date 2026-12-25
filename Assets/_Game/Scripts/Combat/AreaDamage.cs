using Game.Player;
using UnityEngine;

namespace Game.Combat
{
    public static class AreaDamage
    {
        const float MaxHeight = 3f;

        /// <summary>Host only. Hurts everyone standing in a circle, except whoever caused it.</summary>
        public static void Hit(Vector3 center, float radius, int damage, Health attacker)
        {
            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                if (player.Health == attacker) continue;
                Vector3 offset = player.transform.position - center;
                if (Mathf.Abs(offset.y) > MaxHeight) continue;
                offset.y = 0f;
                if (offset.magnitude <= radius) player.Health.TakeDamage(damage, attacker.OwnerClientId);
            }
        }
    }
}
