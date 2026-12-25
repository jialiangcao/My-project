using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A player's health, and the shield that takes damage before it. Only the host can change them;
    /// everyone else gets the new values.
    /// </summary>
    public class Health : NetworkBehaviour
    {
        public const int Max = 100;

        // Starts full, so a player is never briefly "dead" while spawning.
        readonly NetworkVariable<int> current = new(Max);

        readonly NetworkVariable<int> shield = new();
        readonly NetworkVariable<double> shieldEnd = new(); // On the host's clock.

        /// <summary>Host only. While true, nothing hurts this player. Used between rounds.</summary>
        public bool IsProtected { get; set; }

        /// <summary>Host only. False between rounds and inside an Ice Box.</summary>
        public bool CanBeHurt => IsAlive && !IsProtected && !status.Has(StatusType.Frozen);

        public int Current => current.Value;
        public bool IsFull => current.Value >= Max;
        public int Shield => shield.Value;
        public float ShieldTimeLeft => Mathf.Max(0f, (float)(shieldEnd.Value - NetworkManager.ServerTime.Time));
        public bool IsAlive => current.Value > 0;

        /// <summary>Runs on every computer when health changes: (old, new).</summary>
        public event Action<int, int> Changed;

        /// <summary>Runs on the host only, with the id of the player who got the kill.</summary>
        public event Action<ulong> Died;

        StatusEffects status;

        void Awake() => status = GetComponent<StatusEffects>();

        public override void OnNetworkSpawn() => current.OnValueChanged += OnChanged;
        public override void OnNetworkDespawn() => current.OnValueChanged -= OnChanged;

        void OnChanged(int before, int after) => Changed?.Invoke(before, after);

        void Update()
        {
            if (IsSpawned && IsServer && shield.Value > 0 && ShieldTimeLeft <= 0f) shield.Value = 0;
        }

        /// <summary>Host only. The shield takes damage first. Returns true if this killed the player.</summary>
        public bool TakeDamage(int amount, ulong attackerId)
        {
            if (!IsServer || !CanBeHurt || amount <= 0) return false;

            int absorbed = Mathf.Min(shield.Value, amount);
            shield.Value -= absorbed;
            current.Value = Mathf.Max(0, current.Value - (amount - absorbed));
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

        /// <summary>Host only. Replaces any shield already there.</summary>
        public void AddShield(int amount, float duration)
        {
            if (!IsServer || !IsAlive) return;
            shield.Value = amount;
            shieldEnd.Value = NetworkManager.ServerTime.Time + duration;
        }

        /// <summary>Host only.</summary>
        public void RestoreToFull()
        {
            if (!IsServer) return;
            shield.Value = 0;
            current.Value = Max;
        }
    }
}
