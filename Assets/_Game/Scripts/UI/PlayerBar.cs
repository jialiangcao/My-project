using Game.Combat;
using Game.Player;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The health bar and effects shown over one opponent's head.</summary>
    public class PlayerBar : MonoBehaviour
    {
        [SerializeField] HealthBar healthBar;
        [SerializeField] StatusRow statusRow;

        public void Show(NetworkPlayer player, Vector3 screenPosition)
        {
            transform.position = new Vector3(screenPosition.x, screenPosition.y, 0f);
            healthBar.Show(player.Health);
            statusRow.Show(player.Health, player.GetComponent<StatusEffects>());
        }
    }
}
