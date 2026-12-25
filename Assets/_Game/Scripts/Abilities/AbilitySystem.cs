using System;
using Game.Combat;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>
    /// A player's hotbar. Only the host changes anything; the owner says which abilities they picked,
    /// then asks to use a slot. Some abilities work at once. Others load your next shot:
    /// WeaponController takes the loaded ability when you fire, and tells us where the shot landed.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(StatusEffects))]
    public class AbilitySystem : NetworkBehaviour
    {
        public const int None = -1;

        [SerializeField] AbilityCatalog catalog;
        [SerializeField] PlayerControls input;
        [SerializeField] GroundZone stormPrefab;
        [SerializeField] GroundZone bombPrefab;
        [Tooltip("What a storm or bomb can land on: everything except players.")]
        [SerializeField] LayerMask floorLayers;

        NetworkList<int> loadout; // One AbilityType per slot.
        // When each slot can be used again, on the host's clock, which every computer can read.
        NetworkList<double> readyTimes;
        readonly NetworkVariable<int> armedSlot = new(None);

        Health health;
        StatusEffects status;
        bool hasChosen; // Host only.

        public int SlotCount => loadout.Count;

        /// <summary>The slot loaded into the next shot, or None.</summary>
        public int ArmedSlot => armedSlot.Value;

        /// <summary>Runs on every computer when this player uses an ability, or loads it into the next shot.</summary>
        public event Action<AbilityDefinition> Used;

        void Awake()
        {
            health = GetComponent<Health>();
            status = GetComponent<StatusEffects>();
            loadout = new NetworkList<int>();
            readyTimes = new NetworkList<double>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                foreach (int ability in Loadout.Default)
                {
                    loadout.Add(ability);
                    readyTimes.Add(0);
                }
            }
            if (IsOwner) ChooseRpc(input.IsHuman ? Loadout.Load() : Loadout.Random());
        }

        /// <summary>The ability in a slot, or null if there isn't one.</summary>
        public AbilityDefinition Get(int slot) =>
            slot >= 0 && slot < loadout.Count ? catalog.Get((AbilityType)loadout[slot]) : null;

        public float CooldownLeft(int slot) => slot < readyTimes.Count
            ? Mathf.Max(0f, (float)(readyTimes[slot] - NetworkManager.ServerTime.Time))
            : 0f;

        void Update()
        {
            if (!IsSpawned || !IsOwner || !health.IsAlive) return;
            if (input.AbilityPressed != None) UseRpc(input.AbilityPressed);
        }

        // ---------------------------------------------------------------- Host

        /// <summary>Sent once, on joining, so nobody can swap abilities during a fight.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ChooseRpc(int[] choice)
        {
            if (hasChosen || !Loadout.IsValid(choice)) return;
            hasChosen = true;
            for (int i = 0; i < choice.Length; i++) loadout[i] = choice[i];
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseRpc(int slot)
        {
            AbilityDefinition ability = Get(slot);
            if (ability == null || !health.IsAlive || !status.CanAct || CooldownLeft(slot) > 0f) return;

            if (ability.NeedsShot)
            {
                // Pressing it again unloads it. Pressing another one swaps. Neither costs anything.
                armedSlot.Value = armedSlot.Value == slot ? None : slot;
                if (armedSlot.Value == slot) ShowUseRpc(slot);
                return;
            }

            // Don't waste a heal on full health.
            if (ability.type is AbilityType.Heal or AbilityType.IceBox && health.IsFull) return;

            UseOnSelf(ability);
            StartCooldown(slot);
            ShowUseRpc(slot);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ShowUseRpc(int slot)
        {
            AbilityDefinition ability = Get(slot);
            if (ability != null) Used?.Invoke(ability);
        }

        void UseOnSelf(AbilityDefinition ability)
        {
            switch (ability.type)
            {
                case AbilityType.Shield: health.AddShield(ability.amount, ability.duration); break;
                case AbilityType.Heal: health.Heal(ability.amount); break;
                case AbilityType.Swords: status.SpinSwords(ability.amount, ability.duration, ability.radius); break;
                case AbilityType.IceBox: status.Freeze(ability.amount, ability.duration); break;
                case AbilityType.Grasp: status.ReadyGrasp(ability.duration, ability.amount); break;
            }
        }

        /// <summary>Host only. Uses up the loaded ability. Returns its slot, or None.</summary>
        public int TakeArmed()
        {
            int slot = armedSlot.Value;
            if (slot == None) return None;

            armedSlot.Value = None;
            StartCooldown(slot);
            return slot;
        }

        /// <summary>Host only. Applies a loaded ability where the shot landed. Target is null on a miss.</summary>
        public void Land(int slot, Vector3 origin, Vector3 end, Health target)
        {
            AbilityDefinition ability = Get(slot);
            if (ability == null) return;

            if (ability.type == AbilityType.Storm) SpawnZone(stormPrefab, ability, origin, end);
            else if (ability.type == AbilityType.Explosive) SpawnZone(bombPrefab, ability, origin, end);
            if (target == null) return; // The rest need a hit, so they're wasted.

            var victim = target.GetComponent<StatusEffects>();
            switch (ability.type)
            {
                case AbilityType.Bleed: victim.Bleed(ability.amount, ability.duration, OwnerClientId); break;
                case AbilityType.Root: victim.Apply(StatusType.Root, ability.duration); break;
                case AbilityType.Blind: victim.Apply(StatusType.Blind, ability.duration); break;
                case AbilityType.Chain: status.PullTowards(target, ability.amount, ability.duration); break;
            }
        }

        void SpawnZone(GroundZone prefab, AbilityDefinition ability, Vector3 origin, Vector3 end)
        {
            // Step back from whatever was hit, then drop to the floor below. A shot over the
            // arena wall finds no floor, so it's wasted.
            Vector3 above = Vector3.MoveTowards(end, origin, 0.3f);
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit floor, 100f, floorLayers,
                                 QueryTriggerInteraction.Ignore)) return;

            Instantiate(prefab, floor.point, Quaternion.identity).Begin(ability, NetworkObject);
        }

        void StartCooldown(int slot) => readyTimes[slot] = NetworkManager.ServerTime.Time + Get(slot).cooldown;

        /// <summary>Host only. Used at the start of each round.</summary>
        public void MakeAllReady()
        {
            armedSlot.Value = None;
            for (int i = 0; i < readyTimes.Count; i++) readyTimes[i] = 0;
        }
    }
}
