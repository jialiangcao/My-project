using Game.Combat;
using Game.Perception;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Crosshair, health, ammo, hit markers and the death message for the local player. It only
    /// reads the game's state and never changes it. HudLies may swap in false numbers.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField] PerceptionController perception;
        [SerializeField] HudLies lies;
        [SerializeField] GameObject content;
        [SerializeField] GameObject crosshair;
        [SerializeField] TMP_Text healthText;
        [SerializeField] Image healthFill;
        [SerializeField] TMP_Text ammoText;
        [SerializeField] Graphic hitMarker;
        [SerializeField] Graphic damageFlash;
        [SerializeField] TMP_Text deathText;

        [Header("Look")]
        [SerializeField] Color hitColor = Color.white;
        [SerializeField] Color killColor = Color.red;
        [SerializeField, Range(0f, 1f)] float damageFlashStrength = 0.35f;
        [SerializeField, Min(0.1f)] float fadeSpeed = 4f;

        // The player we're currently showing.
        Health health;
        WeaponController weapon;
        Respawner respawner;
        float respawnTime;

        void OnDisable() => Follow(null);

        void Update()
        {
            NetworkManager network = NetworkManager.Singleton;
            NetworkObject player = network != null ? network.LocalClient?.PlayerObject : null;
            if (player == null) Follow(null);
            else if (health == null || health.gameObject != player.gameObject) Follow(player);

            content.SetActive(health != null);
            if (health == null) return;

            crosshair.SetActive(health.IsAlive);
            int shownHealth = lies.HealthToShow(health.Current, Health.Max);
            healthText.text = shownHealth.ToString();
            healthFill.rectTransform.anchorMax = new Vector2((float)shownHealth / Health.Max, 1f);

            int magazine = weapon.Weapon.magazineSize;
            ammoText.text = weapon.IsReloading ? "Reloading" : $"{lies.AmmoToShow(weapon.Ammo, magazine)} / {magazine}";

            deathText.gameObject.SetActive(!health.IsAlive);
            int secondsLeft = Mathf.Max(1, Mathf.CeilToInt(respawnTime - Time.time));
            deathText.text = $"You died\n<size=50%>Respawning in {secondsLeft}</size>";

            Fade(hitMarker);
            Fade(damageFlash);
        }

        void Follow(NetworkObject player)
        {
            if (health != null) health.Changed -= OnHealthChanged;
            if (weapon != null) weapon.HitConfirmed -= OnHitConfirmed;
            health = null;
            weapon = null;
            if (player == null) return;

            health = player.GetComponent<Health>();
            weapon = player.GetComponent<WeaponController>();
            respawner = player.GetComponent<Respawner>();
            health.Changed += OnHealthChanged;
            weapon.HitConfirmed += OnHitConfirmed;
            SetAlpha(hitMarker, 0f);
            SetAlpha(damageFlash, 0f);
        }

        void OnHealthChanged(int before, int after)
        {
            if (after < before) SetAlpha(damageFlash, damageFlashStrength * perception.FlashStrength);
            if (after <= 0) respawnTime = Time.time + respawner.RespawnDelay;
        }

        void OnHitConfirmed(bool killed) => hitMarker.color = killed ? killColor : hitColor;

        void Fade(Graphic graphic) =>
            SetAlpha(graphic, Mathf.MoveTowards(graphic.color.a, 0f, fadeSpeed * Time.deltaTime));

        static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
