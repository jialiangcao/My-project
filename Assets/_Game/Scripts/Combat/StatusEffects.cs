using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>Everything that can be affecting a player for a while. The shield is in Health.</summary>
    public enum StatusType { Bleed, Root, Swords, Frozen, Grasp, Stun, Blind, Pulled }

    /// <summary>
    /// What is affecting this player, and for how much longer. Only the host changes it. Movement,
    /// shooting, the HUD and the visuals all read it from here.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class StatusEffects : NetworkBehaviour
    {
        const float PullStopDistance = 2f;

        static readonly int TypeCount = Enum.GetValues(typeof(StatusType)).Length;

        // When each effect ends, on the host's clock, which every computer can read.
        NetworkList<double> endTimes;
        readonly NetworkVariable<NetworkObjectReference> pullTarget = new();
        readonly NetworkVariable<float> pullSpeed = new();

        Health health;

        // Host only.
        readonly SecondTimer bleedTimer = new(), swordTimer = new(), healTimer = new();
        int bleedDamage, swordDamage, healAmount;
        ulong bleedAttackerId;
        float swordRadius, stunTime;

        /// <summary>False while frozen or stunned: no shooting and no abilities.</summary>
        public bool CanAct => !Has(StatusType.Frozen) && !Has(StatusType.Stun);
        public bool CanMove => CanAct && !Has(StatusType.Root);

        void Awake()
        {
            health = GetComponent<Health>();
            endTimes = new NetworkList<double>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            for (int i = 0; i < TypeCount; i++) endTimes.Add(0);
            health.Died += OnDied;
        }

        public override void OnNetworkDespawn() => health.Died -= OnDied;

        public bool Has(StatusType type) => TimeLeft(type) > 0f;

        public float TimeLeft(StatusType type)
        {
            if (!IsSpawned || endTimes.Count <= (int)type) return 0f;
            return Mathf.Max(0f, (float)(endTimes[(int)type] - NetworkManager.ServerTime.Time));
        }

        /// <summary>The player this one is being pulled to, or null.</summary>
        public Transform GetPull(out float speed)
        {
            speed = pullSpeed.Value;
            if (!Has(StatusType.Pulled) || !pullTarget.Value.TryGet(out NetworkObject target)) return null;
            return Vector3.Distance(target.transform.position, transform.position) > PullStopDistance
                ? target.transform : null;
        }

        // ---------------------------------------------------------------- Host

        /// <summary>Host only. Having it already restarts it.</summary>
        public void Apply(StatusType type, float duration)
        {
            if (IsServer && health.IsAlive) endTimes[(int)type] = NetworkManager.ServerTime.Time + duration;
        }

        void Remove(StatusType type)
        {
            if (Has(type)) endTimes[(int)type] = 0;
        }

        /// <summary>Host only. Hurts once per second.</summary>
        public void Bleed(int damagePerSecond, float duration, ulong attackerId)
        {
            if (!health.IsAlive) return;
            bleedDamage = damagePerSecond;
            bleedAttackerId = attackerId;
            bleedTimer.Start(duration);
            Apply(StatusType.Bleed, duration);
        }

        /// <summary>Host only. Hurts opponents close to this player once per second.</summary>
        public void SpinSwords(int damagePerSecond, float duration, float radius)
        {
            swordDamage = damagePerSecond;
            swordRadius = radius;
            swordTimer.Start(duration);
            Apply(StatusType.Swords, duration);
        }

        /// <summary>Host only. Heals once per second. Meanwhile this player can't act or be hurt (see Health.CanBeHurt).</summary>
        public void Freeze(int healPerSecond, float duration)
        {
            healAmount = healPerSecond;
            healTimer.Start(duration);
            Apply(StatusType.Frozen, duration);
        }

        /// <summary>Host only. The next opponent to shoot this player gets stunned.</summary>
        public void ReadyGrasp(float duration, float stunSeconds)
        {
            stunTime = stunSeconds;
            Apply(StatusType.Grasp, duration);
        }

        /// <summary>Host only. Call when a bullet hits this player.</summary>
        public void OnShotBy(StatusEffects shooter)
        {
            if (!Has(StatusType.Grasp)) return;
            Remove(StatusType.Grasp);
            shooter.Apply(StatusType.Stun, stunTime);
        }

        /// <summary>Host only. PlayerMotor does the moving, on the owner's computer.</summary>
        public void PullTowards(Health target, float speed, float longest)
        {
            pullTarget.Value = target.NetworkObject;
            pullSpeed.Value = speed;
            Apply(StatusType.Pulled, longest);
        }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;

            if (bleedTimer.Tick()) health.TakeDamage(bleedDamage, bleedAttackerId);
            if (swordTimer.Tick()) AreaDamage.Hit(transform.position, swordRadius, swordDamage, health);
            if (healTimer.Tick()) health.Heal(healAmount);

            // Arrived, or the target is gone, or something is holding this player in place.
            if (Has(StatusType.Pulled) && (GetPull(out _) == null || !CanMove)) Remove(StatusType.Pulled);
        }

        void OnDied(ulong killerId) => Clear();

        /// <summary>Host only.</summary>
        public void Clear()
        {
            bleedTimer.Stop();
            swordTimer.Stop();
            healTimer.Stop();
            for (int i = 0; i < endTimes.Count; i++) endTimes[i] = 0;
        }
    }
}
