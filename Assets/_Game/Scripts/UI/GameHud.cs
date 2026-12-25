using Game.Abilities;
using Game.Combat;
using Game.Player;
using Game.Sounds;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Crosshair, health, status effects and hit markers for the local player. It only reads the game's
    /// state and never changes it. AbilityHud shows the hotbar, RoundScreen the score.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        static readonly int Cover = Shader.PropertyToID("_Cover"), Streaks = Shader.PropertyToID("_Streaks");

        [SerializeField] GameObject content;
        [SerializeField] GameObject crosshair;
        [Tooltip("These take the color of the ability loaded into your next shot.")]
        [SerializeField] Graphic[] crosshairLines;
        [SerializeField] HealthBar healthBar;
        [Tooltip("Creeps in from the edges of the view: ink, frost, vines or blood. Uses the Screen Effect shader.")]
        [SerializeField] Graphic screenTint;
        [Tooltip("Everything affecting you, with the time left.")]
        [SerializeField] StatusRow statusRow;
        [SerializeField] Graphic hitMarker;
        [SerializeField] Graphic damageFlash;

        [Tooltip("Only the shooter hears these, when the host confirms a hit.")]
        [SerializeField] SoundCue hitSound, headshotSound;

        [Header("Look")]
        [SerializeField] Color hitColor = Color.white;
        [SerializeField] Color headshotColor = new(1f, 0.8f, 0.2f);
        [SerializeField] Color killColor = Color.red;
        [SerializeField] Color blindColor = new(0.01f, 0.01f, 0.02f, 1f);
        [SerializeField] Color frozenColor = new(0.7f, 0.93f, 1f, 0.85f);
        [SerializeField] Color stunColor = new(0.08f, 0.2f, 0.04f, 0.9f);
        [SerializeField] Color bleedColor = new(0.45f, 0f, 0f, 0.75f);
        [SerializeField] Color shieldColor = new(0.3f, 0.7f, 1f, 0.35f);
        [SerializeField, Range(0f, 1f)] float damageFlashStrength = 0.35f;
        [SerializeField, Min(0.1f)] float fadeSpeed = 4f;

        // The player we're currently showing.
        Health health;
        WeaponController weapon;
        StatusEffects effects;
        AbilitySystem abilities;
        Material screenMaterial; // Our own copy, so the file on disk never changes.
        float screenCover;

        void Awake() => screenTint.material = screenMaterial = new Material(screenTint.material);
        void OnDestroy() => Destroy(screenMaterial);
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
            healthBar.Show(health);
            statusRow.Show(health, effects);
            ShowScreenTint();

            AbilityDefinition loaded = abilities.Get(abilities.ArmedSlot);
            foreach (Graphic line in crosshairLines) line.color = loaded != null ? loaded.color : Color.white;

            Fade(hitMarker);
            Fade(damageFlash);
        }

        /// <summary>Shows the worst thing affecting you, creeping in from the edges and back out.</summary>
        void ShowScreenTint()
        {
            const float early = 0.35f; // Starts clearing this long before it ends.
            (Color color, float cover, float veins) =
                effects.TimeLeft(StatusType.Blind) > early ? (blindColor, 1f, 1f)
                : effects.TimeLeft(StatusType.Frozen) > early ? (frozenColor, 0.62f, 1f)
                : effects.TimeLeft(StatusType.Stun) > early ? (stunColor, 0.6f, 1f)
                : effects.Has(StatusType.Bleed) ? (bleedColor, 0.36f + 0.07f * Mathf.Sin(Time.time * 6f), 0f)
                : health.Shield > 0 ? (shieldColor, 0.36f, 0f)
                : (screenTint.color, 0f, screenMaterial.GetFloat(Streaks));

            screenTint.color = color;
            screenCover = Mathf.MoveTowards(screenCover, cover, 5f * Time.deltaTime);
            screenMaterial.SetFloat(Cover, screenCover);
            screenMaterial.SetFloat(Streaks, veins);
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
            effects = player.GetComponent<StatusEffects>();
            abilities = player.GetComponent<AbilitySystem>();
            health.Changed += OnHealthChanged;
            weapon.HitConfirmed += OnHitConfirmed;
            SetAlpha(hitMarker, 0f);
            SetAlpha(damageFlash, 0f);
        }

        void OnHealthChanged(int before, int after)
        {
            if (after < before) SetAlpha(damageFlash, damageFlashStrength * ComfortSettings.FlashStrength);
        }

        void OnHitConfirmed(bool killed, bool headshot)
        {
            hitMarker.color = killed ? killColor : headshot ? headshotColor : hitColor;
            (headshot ? headshotSound : hitSound).Play();
        }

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
