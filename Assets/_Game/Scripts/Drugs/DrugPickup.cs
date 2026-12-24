using Unity.Netcode;
using UnityEngine;

namespace Game.Drugs
{
    /// <summary>
    /// A drug lying in the arena. Walk over it to carry it. The host decides who got it, so two
    /// players can't both take the same one.
    /// </summary>
    public class DrugPickup : NetworkBehaviour
    {
        [SerializeField] DrugDefinition drug;
        [SerializeField, Min(0f)] float respawnTime = 12f;
        [SerializeField, Min(0.1f)] float pickupRadius = 1.2f;

        [Header("Look")]
        [SerializeField] Transform visual;
        [SerializeField] Renderer coloredPart;
        [SerializeField] float spinSpeed = 90f;

        readonly NetworkVariable<bool> isAvailable = new(true);
        float availableAgainTime;

        void Awake()
        {
            // Changes the color of this one object without needing a material per drug.
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", drug.color);
            coloredPart.SetPropertyBlock(block);
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) isAvailable.Value = true;
            isAvailable.OnValueChanged += OnAvailableChanged;
            visual.gameObject.SetActive(isAvailable.Value);
        }

        public override void OnNetworkDespawn() => isAvailable.OnValueChanged -= OnAvailableChanged;

        void OnAvailableChanged(bool before, bool after) => visual.gameObject.SetActive(after);

        void Update()
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (!IsSpawned || !IsServer) return;

            if (isAvailable.Value) GiveToNearbyPlayer();
            else if (Time.time >= availableAgainTime) isAvailable.Value = true;
        }

        void GiveToNearbyPlayer()
        {
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                if (Vector3.Distance(client.PlayerObject.transform.position, transform.position) > pickupRadius) continue;
                if (!client.PlayerObject.GetComponent<DrugSystem>().TryCarry(drug)) continue; // Hands full.

                isAvailable.Value = false;
                availableAgainTime = Time.time + respawnTime;
                return;
            }
        }
    }
}
