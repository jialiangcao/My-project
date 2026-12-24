using UnityEngine;

namespace Game.Networking
{
    /// <summary>Where players appear. Each child object is one spawn point, in order.</summary>
    public class SpawnPoints : MonoBehaviour
    {
        public int Count => transform.childCount;

        public Transform Get(int slot) => transform.GetChild(slot % Count);
    }
}
