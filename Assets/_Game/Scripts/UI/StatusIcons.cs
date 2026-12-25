using System;
using Game.Combat;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The picture for each effect a player can have on them.</summary>
    [CreateAssetMenu(menuName = "Game/Status Icons")]
    public class StatusIcons : ScriptableObject
    {
        [Serializable]
        struct Entry
        {
            public StatusType type;
            public Sprite icon;
        }

        [SerializeField] Sprite shield;
        [SerializeField] Entry[] entries;

        public Sprite Shield => shield;

        public Sprite Get(StatusType type)
        {
            foreach (Entry entry in entries)
                if (entry.type == type) return entry.icon;
            return null;
        }
    }
}
