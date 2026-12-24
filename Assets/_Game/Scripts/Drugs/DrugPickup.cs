using System.Collections.Generic;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Drugs
{
    /// <summary>
    /// A spot where drugs appear. Walk over it to carry the drug; after a while a new random one
    /// takes its place. One spot holds one drug, so the number of spots is the most there can be on
    /// the map. The host decides who got it, so two players can't both take the same one.
    /// </summary>
    public class DrugPickup : NetworkBehaviour
    {
        static readonly List<DrugPickup> spots = new();

        [SerializeField] DrugCatalog catalog;
        [SerializeField, Min(0f)] float respawnTime = 12f;
        [SerializeField, Min(0.1f)] float pickupRadius = 1.2f;

        [Header("Look")]
        [SerializeField] Transform visual;
        [SerializeField] Renderer coloredPart;
        [SerializeField] float spinSpeed = 90f;

        // Which drug is here, as a position in the catalog. None while waiting for the next one.
        readonly NetworkVariable<int> drugId = new(DrugCatalog.None);
        float refillTime;

        public bool IsAvailable => drugId.Value != DrugCatalog.None;

        void Awake() => visual.gameObject.SetActive(false); // Empty until a game starts.

        public override void OnNetworkSpawn()
        {
            spots.Add(this);
            drugId.OnValueChanged += OnDrugChanged;
            if (IsServer)
            {
                drugId.Value = DrugCatalog.None; // Forget the last game.
                drugId.Value = PickRandomDrug();
            }
            ShowDrug();
        }

        public override void OnNetworkDespawn()
        {
            spots.Remove(this);
            drugId.OnValueChanged -= OnDrugChanged;
            visual.gameObject.SetActive(false);
        }

        void OnDrugChanged(int before, int after) => ShowDrug();

        void ShowDrug()
        {
            DrugDefinition drug = catalog.Get(drugId.Value);
            visual.gameObject.SetActive(drug != null);
            if (drug == null) return;

            // Changes the color of this one object without needing a material per drug.
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", drug.color);
            coloredPart.SetPropertyBlock(block);
        }

        void Update()
        {
            visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (!IsSpawned || !IsServer) return;

            if (IsAvailable) GiveToNearbyPlayer();
            else if (Time.time >= refillTime) drugId.Value = PickRandomDrug();
        }

        /// <summary>Random, but only among the drugs the map has fewest of, so there's always a mix.</summary>
        int PickRandomDrug()
        {
            var options = new List<int>();
            int fewest = int.MaxValue;
            for (int id = 0; id < catalog.Count; id++)
            {
                int onMap = 0;
                foreach (DrugPickup spot in spots)
                    if (spot.drugId.Value == id) onMap++;

                if (onMap > fewest) continue;
                if (onMap < fewest) options.Clear();
                fewest = onMap;
                options.Add(id);
            }
            return options.Count > 0 ? options[Random.Range(0, options.Count)] : DrugCatalog.None;
        }

        void GiveToNearbyPlayer()
        {
            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                if (Vector3.Distance(player.transform.position, transform.position) > pickupRadius) continue;
                if (!player.GetComponent<DrugSystem>().TryCarry(catalog.Get(drugId.Value))) continue; // Hands full.

                drugId.Value = DrugCatalog.None;
                refillTime = Time.time + respawnTime;
                return;
            }
        }
    }
}
