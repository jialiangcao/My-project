using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Drugs
{
    /// <summary>A drug currently affecting a player.</summary>
    public struct ActiveDrug : INetworkSerializeByMemcpy, IEquatable<ActiveDrug>
    {
        public int drugId;
        public double endTime; // On the host's clock, which every computer can read.

        public bool Equals(ActiveDrug other) => drugId == other.drugId && endTime.Equals(other.endTime);
    }

    /// <summary>
    /// The drugs a player carries, the ones affecting them, and their meter. Only the host changes
    /// these. The owner just asks to use a slot.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerStats))]
    public class DrugSystem : NetworkBehaviour
    {
        public const int SlotCount = 2;
        public const float MaxMeter = 100f;

        [SerializeField] DrugCatalog catalog;
        [SerializeField] DrugSettings settings;
        [SerializeField] PlayerControls input;

        // A NetworkList is a list that copies itself to everyone when it changes.
        NetworkList<int> carried;
        NetworkList<ActiveDrug> active;
        readonly NetworkVariable<int> meter = new();

        Health health;
        PlayerStats stats;

        // Host only.
        float exactMeter;
        float decayStartTime;
        float overdoseTimer;
        float healProgress; // Part of a health point, saved up until it makes a whole one.

        public DrugSettings Settings => settings;
        public int Meter => meter.Value;
        public bool IsOverdosing => meter.Value > settings.overdoseAbove;
        public int ActiveCount => active.Count;

        void Awake()
        {
            health = GetComponent<Health>();
            stats = GetComponent<PlayerStats>();
            carried = new NetworkList<int>();
            active = new NetworkList<ActiveDrug>();
        }

        public override void OnNetworkSpawn()
        {
            active.OnListChanged += OnActiveChanged;
            if (IsServer)
            {
                for (int i = 0; i < SlotCount; i++) carried.Add(DrugCatalog.None);
                health.Died += OnDied;
            }
            RefreshStats(); // We may have joined while drugs were already active.
        }

        public override void OnNetworkDespawn()
        {
            active.OnListChanged -= OnActiveChanged;
            health.Died -= OnDied;
        }

        /// <summary>The drug in a slot, or null if it's empty.</summary>
        public DrugDefinition GetCarried(int slot) => slot < carried.Count ? catalog.Get(carried[slot]) : null;

        public DrugDefinition GetActive(int index, out float secondsLeft)
        {
            secondsLeft = Mathf.Max(0f, (float)(active[index].endTime - NetworkManager.ServerTime.Time));
            return catalog.Get(active[index].drugId);
        }

        void Update()
        {
            if (!IsSpawned || !health.IsAlive) return;

            if (IsOwner)
            {
                if (input.UseDrug1Pressed) UseDrugRpc(0);
                if (input.UseDrug2Pressed) UseDrugRpc(1);
            }

            if (IsServer)
            {
                RemoveExpired();
                HealFromDrugs();
                UpdateMeter();
            }
        }

        // ---------------------------------------------------------------- Host

        /// <summary>Host only. Returns false if there is no free slot.</summary>
        public bool TryCarry(DrugDefinition drug)
        {
            if (!IsServer || !health.IsAlive) return false;

            int slot = carried.IndexOf(DrugCatalog.None);
            if (slot < 0) return false;

            int id = catalog.IdOf(drug);
            if (id == DrugCatalog.None)
            {
                Debug.LogError($"{drug.name} is missing from the DrugCatalog.", catalog);
                return false;
            }
            carried[slot] = id;
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseDrugRpc(int slot)
        {
            if (!health.IsAlive || slot < 0 || slot >= carried.Count) return;

            int id = carried[slot];
            DrugDefinition drug = catalog.Get(id);
            if (drug == null) return;

            carried[slot] = DrugCatalog.None;
            Activate(id, drug.duration);

            exactMeter = Mathf.Min(MaxMeter, exactMeter + drug.meterCost);
            decayStartTime = Time.time + settings.decayDelay;
        }

        /// <summary>The same drug twice restarts its time instead of doubling its strength.</summary>
        void Activate(int id, float duration)
        {
            var entry = new ActiveDrug { drugId = id, endTime = NetworkManager.ServerTime.Time + duration };
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].drugId != id) continue;
                active[i] = entry;
                return;
            }
            active.Add(entry);
        }

        void RemoveExpired()
        {
            // Backwards, because removing an item shifts the ones after it.
            for (int i = active.Count - 1; i >= 0; i--)
                if (NetworkManager.ServerTime.Time >= active[i].endTime)
                    active.RemoveAt(i);
        }

        void HealFromDrugs()
        {
            float perSecond = 0f;
            foreach (ActiveDrug entry in active)
            {
                DrugDefinition drug = catalog.Get(entry.drugId);
                if (drug != null) perSecond += drug.healPerSecond;
            }

            healProgress = perSecond > 0f ? healProgress + perSecond * Time.deltaTime : 0f;
            int wholePoints = Mathf.FloorToInt(healProgress);
            healProgress -= wholePoints;
            health.Heal(wholePoints);
        }

        void UpdateMeter()
        {
            if (Time.time >= decayStartTime)
                exactMeter = Mathf.Max(0f, exactMeter - settings.decayPerSecond * Time.deltaTime);
            meter.Value = Mathf.CeilToInt(exactMeter); // Whole numbers, so it's only sent when they change.

            if (!IsOverdosing)
            {
                overdoseTimer = 0f;
                return;
            }

            overdoseTimer += Time.deltaTime;
            if (overdoseTimer < 1f) return;
            overdoseTimer -= 1f;
            health.TakeDamage(settings.overdoseDamagePerSecond, OwnerClientId);
        }

        void OnDied(ulong killerId)
        {
            active.Clear();
            for (int i = 0; i < carried.Count; i++) carried[i] = DrugCatalog.None;
            exactMeter = overdoseTimer = healProgress = 0f;
            meter.Value = 0;
        }

        // ---------------------------------------------------------------- Everyone

        void OnActiveChanged(NetworkListEvent<ActiveDrug> change) => RefreshStats();

        void RefreshStats()
        {
            var modifiers = new List<StatModifier>();
            foreach (ActiveDrug entry in active)
            {
                DrugDefinition drug = catalog.Get(entry.drugId);
                if (drug != null) modifiers.AddRange(drug.modifiers);
            }
            stats.Recalculate(modifiers);
        }
    }
}
