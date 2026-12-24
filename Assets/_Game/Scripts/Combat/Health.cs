using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A player's health. Only the host can change it; everyone else gets the new value.
    /// </summary>
    public class Health : NetworkBehaviour
    {
        public const int Max = 100;

        // Starts full, so a player is never briefly "dead" while spawning.
        readonly NetworkVariable<int> current = new(Max);

        public int Current => current.Value;
        public bool IsAlive => current.Value > 0;

        /// <summary>Runs on every computer when health changes: (old, new).</summary>
        public event Action<int, int> Changed;

        /// <summary>Runs on the host only, with the id of the player who got the kill.</summary>
        public event Action<ulong> Died;

        public override void OnNetworkSpawn() => current.OnValueChanged += OnChanged;
        public override void OnNetworkDespawn() => current.OnValueChanged -= OnChanged;

        void OnChanged(int before, int after) => Changed?.Invoke(before, after);

        /// <summary>Host only. Returns true if this killed the player.</summary>
        public bool TakeDamage(int amount, ulong attackerId)
        {
            if (!IsServer || !IsAlive || amount <= 0) return false;

            current.Value = Mathf.Max(0, current.Value - amount);
            if (IsAlive) return false;

            Died?.Invoke(attackerId);
            return true;
        }

        /// <summary>Host only. Can't bring back the dead.</summary>
        public void Heal(int amount)
        {
            if (!IsServer || !IsAlive || amount <= 0) return;
            current.Value = Mathf.Min(Max, current.Value + amount);
        }

        /// <summary>Host only.</summary>
        public void RestoreToFull()
        {
            if (IsServer) current.Value = Max;
        }
    }
}
