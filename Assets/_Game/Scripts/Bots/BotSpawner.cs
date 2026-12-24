using Game.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>Adds a bot when a practice game starts. It leaves by itself when the game ends.</summary>
    public class BotSpawner : MonoBehaviour
    {
        const int BotSlot = 1; // You are slot 0.

        [SerializeField] ConnectionManager connection;
        [SerializeField] SpawnPoints spawnPoints;
        [SerializeField] NetworkObject botPrefab;

        NetworkObject bot;

        void OnEnable() => connection.StateChanged += OnStateChanged;

        void OnDisable()
        {
            connection.StateChanged -= OnStateChanged;
            BotNavigation.Clear();
        }

        void OnStateChanged()
        {
            if (connection.State == LinkState.Offline) BotNavigation.Clear();
            if (connection.State != LinkState.Online || !connection.IsPractice || bot != null) return;

            BotNavigation.Build();
            Transform spawn = spawnPoints.Get(BotSlot);
            bot = Instantiate(botPrefab, spawn.position, spawn.rotation);
            bot.Spawn(destroyWithScene: true);
        }
    }
}
