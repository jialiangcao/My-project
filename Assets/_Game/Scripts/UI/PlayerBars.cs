using System.Collections.Generic;
using Game.Player;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Puts a bar over every opponent you can see. Hidden behind walls, so it never gives away where
    /// someone is.
    /// </summary>
    public class PlayerBars : MonoBehaviour
    {
        [SerializeField] PlayerBar template;
        [Tooltip("What hides a bar: everything except players.")]
        [SerializeField] LayerMask wallLayers;
        [Tooltip("Metres above the head.")]
        [SerializeField] float gap = 0.2f;

        readonly List<PlayerBar> bars = new();

        void Awake() => template.gameObject.SetActive(false);

        void LateUpdate() // After everyone has moved.
        {
            Camera view = FindView();
            int used = 0;
            if (view != null)
            {
                foreach (NetworkPlayer player in NetworkPlayer.All)
                {
                    if (player.IsYou || !player.Health.IsAlive || !CanSee(view, player)) continue;
                    Vector3 position = view.WorldToScreenPoint(player.HeadTop + Vector3.up * gap);
                    if (position.z <= 0f) continue; // Behind you.

                    if (used == bars.Count) bars.Add(Instantiate(template, transform));
                    bars[used].gameObject.SetActive(true);
                    bars[used++].Show(player, position);
                }
            }
            for (int i = used; i < bars.Count; i++) bars[i].gameObject.SetActive(false);
        }

        static Camera FindView()
        {
            foreach (NetworkPlayer player in NetworkPlayer.All)
                if (player.IsYou) return player.View;
            return null;
        }

        bool CanSee(Camera view, NetworkPlayer player) =>
            IsClear(view.transform.position, player.HeadTop) || IsClear(view.transform.position, player.Chest);

        bool IsClear(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, wallLayers, QueryTriggerInteraction.Ignore);
    }
}
