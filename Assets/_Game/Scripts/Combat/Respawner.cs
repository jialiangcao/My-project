using System.Collections;
using Game.Networking;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Brings a dead player back after a delay. The host decides when and where. The owner does the
    /// actual move, because each player controls their own position.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(NetworkTransform))]
    public class Respawner : NetworkBehaviour
    {
        const float MoveTimeout = 3f;

        [SerializeField, Min(0f)] float respawnDelay = 3f;

        Health health;
        NetworkTransform networkTransform;

        public float RespawnDelay => respawnDelay;

        void Awake()
        {
            health = GetComponent<Health>();
            networkTransform = GetComponent<NetworkTransform>();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) health.Died += OnDied;
        }

        public override void OnNetworkDespawn()
        {
            health.Died -= OnDied;
            StopAllCoroutines();
        }

        void OnDied(ulong killerId) => StartCoroutine(RespawnAfterDelay());

        // A coroutine: a method that can pause at each "yield" and carry on in a later frame.
        IEnumerator RespawnAfterDelay()
        {
            yield return new WaitForSeconds(respawnDelay);

            Transform spawn = FindSafestSpawn();
            MoveToSpawnRpc(spawn.position, spawn.rotation);

            // Stay dead until the move reaches us, so nobody can be shot at their old position.
            float giveUpAt = Time.time + MoveTimeout;
            while (Vector3.Distance(transform.position, spawn.position) > 1f && Time.time < giveUpAt)
                yield return null;

            health.RestoreToFull();
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void MoveToSpawnRpc(Vector3 position, Quaternion rotation)
        {
            // Teleport, so other players don't see us slide across the map.
            networkTransform.Teleport(position, rotation, transform.localScale);
        }

        /// <summary>The spawn point furthest from the nearest living opponent.</summary>
        Transform FindSafestSpawn()
        {
            var spawns = FindAnyObjectByType<SpawnPoints>();
            Transform best = spawns.Get(0);
            float bestDistance = -1f;

            for (int i = 0; i < spawns.Count; i++)
            {
                Transform spawn = spawns.Get(i);
                float nearest = float.MaxValue;
                foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
                {
                    if (client.ClientId == OwnerClientId || client.PlayerObject == null) continue;
                    if (!client.PlayerObject.GetComponent<Health>().IsAlive) continue;
                    nearest = Mathf.Min(nearest, Vector3.Distance(spawn.position, client.PlayerObject.transform.position));
                }

                if (nearest <= bestDistance) continue;
                bestDistance = nearest;
                best = spawn;
            }
            return best;
        }
    }
}
