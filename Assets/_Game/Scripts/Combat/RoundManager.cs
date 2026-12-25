using System.Collections;
using System.Collections.Generic;
using Game.Abilities;
using Game.Networking;
using Game.Player;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Runs the rounds, on the host only. A death ends the round and gives the opponent a point.
    /// After a pause everyone goes back to their spawn with full health and every ability ready.
    /// There is no final round: the score keeps counting until someone leaves.
    /// </summary>
    public class RoundManager : MonoBehaviour
    {
        const float MoveTimeout = 3f;

        [SerializeField] SpawnPoints spawnPoints;
        [Tooltip("Seconds between a death and the next round.")]
        [SerializeField, Min(0f)] float pause = 3f;

        bool roundOver;

        public float Pause => pause;

        void OnEnable()
        {
            NetworkPlayer.Joined += OnJoined;
            NetworkPlayer.Left += OnLeft;
        }

        void OnDisable()
        {
            NetworkPlayer.Joined -= OnJoined;
            NetworkPlayer.Left -= OnLeft;
        }

        void OnJoined(NetworkPlayer player)
        {
            if (!player.IsServer) return;
            player.Died += OnDied;
            foreach (NetworkPlayer everyone in NetworkPlayer.All) everyone.ClearScore(); // New opponent, new score.
        }

        void OnLeft(NetworkPlayer player)
        {
            player.Died -= OnDied;
            if (NetworkPlayer.All.Count > 0) return;

            StopAllCoroutines(); // The game ended.
            roundOver = false;
        }

        void OnDied(NetworkPlayer loser)
        {
            if (roundOver) return;
            roundOver = true;

            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                // The winner may still be bleeding or in a storm. That can't change the result.
                player.Health.IsProtected = true;
                if (player != loser) player.AddPoint();
            }
            StartCoroutine(StartNextRound());
        }

        // A coroutine: a method that can pause at each "yield" and carry on in a later frame.
        IEnumerator StartNextRound()
        {
            yield return new WaitForSeconds(pause);

            foreach (GroundZone zone in FindObjectsByType<GroundZone>()) zone.NetworkObject.Despawn();

            var moving = new Dictionary<NetworkPlayer, Vector3>();
            for (int i = 0; i < NetworkPlayer.All.Count; i++)
            {
                Transform spawn = spawnPoints.Get(i);
                moving[NetworkPlayer.All[i]] = spawn.position;
                NetworkPlayer.All[i].GetComponent<Respawner>().MoveTo(spawn);
            }

            // Wait until each move reaches us, so nobody can be shot at their old position.
            float giveUpAt = Time.time + MoveTimeout;
            while (moving.Count > 0 && Time.time < giveUpAt)
            {
                foreach (NetworkPlayer player in new List<NetworkPlayer>(moving.Keys))
                    if (player == null || Vector3.Distance(player.transform.position, moving[player]) < 2f)
                        moving.Remove(player);
                yield return null;
            }

            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                player.GetComponent<StatusEffects>().Clear();
                player.GetComponent<AbilitySystem>().MakeAllReady();
                player.Health.IsProtected = false;
                player.Health.RestoreToFull();
            }
            roundOver = false;
        }
    }
}
