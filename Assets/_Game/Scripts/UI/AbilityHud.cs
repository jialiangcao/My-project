using Game.Abilities;
using Unity.Netcode;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The hotbar: which abilities are ready, cooling down or loaded. Only reads state.</summary>
    public class AbilityHud : MonoBehaviour
    {
        [Tooltip("One per ability, in the same order as on the Player prefab.")]
        [SerializeField] AbilitySlotView[] slots;

        void Update()
        {
            NetworkManager network = NetworkManager.Singleton;
            NetworkObject player = network != null ? network.LocalClient?.PlayerObject : null;
            if (player == null || !player.TryGetComponent(out AbilitySystem abilities)) return;

            for (int i = 0; i < slots.Length; i++)
                if (abilities.Get(i) != null)
                    slots[i].Show(abilities.Get(i), abilities.CooldownLeft(i), abilities.ArmedSlot == i);
        }
    }
}
