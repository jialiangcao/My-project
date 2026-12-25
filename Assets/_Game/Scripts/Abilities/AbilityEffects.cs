using Game.Combat;
using Game.Sounds;
using Game.Visuals;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>
    /// What using an ability looks like on whoever uses it: a gesture with a glow in the hand, and
    /// magic around the barrel while a shot is loaded. Each ability also has its own sound, which is
    /// how opponents know what's coming. Lasting effects are in StatusVisuals.
    /// </summary>
    [RequireComponent(typeof(AbilitySystem))]
    public class AbilityEffects : MonoBehaviour
    {
        [SerializeField] GunView gun;
        [SerializeField] OneShotEffect handGlow;
        [SerializeField] OneShotEffect heal;
        [Tooltip("On the barrel.")]
        [SerializeField] ParticleSystem loaded;
        [SerializeField] Light loadedLight;

        AbilitySystem abilities;
        Health health;
        SoundVoice humming;
        int shownSlot = AbilitySystem.None;

        void Awake()
        {
            abilities = GetComponent<AbilitySystem>();
            health = GetComponent<Health>();
            loadedLight.enabled = false;
        }

        void OnEnable() => abilities.Used += OnUsed;
        void OnDisable()
        {
            abilities.Used -= OnUsed;
            Hum(null);
        }

        void Hum(SoundCue sound)
        {
            if (humming != null) humming.Stop();
            humming = sound != null ? sound.Hold(gun.transform) : null;
        }

        void OnUsed(AbilityDefinition ability)
        {
            if (ability.warning != null) ability.warning.PlayOn(gun.transform);
            if (gun.isActiveAndEnabled)
            {
                gun.Cast();
                handGlow.Spawn(gun.CastPoint.position, gun.CastPoint.rotation, 1f, ability.color).transform.SetParent(gun.CastPoint, true);
            }
            if (ability.type == AbilityType.Heal)
                heal.Spawn(transform.position, Quaternion.identity).transform.SetParent(transform, true);
        }

        void Update()
        {
            if (!abilities.IsSpawned) return;
            int slot = health.IsAlive ? abilities.ArmedSlot : AbilitySystem.None;
            if (slot == shownSlot) return;
            shownSlot = slot;
            AbilityDefinition ability = abilities.Get(shownSlot);
            loadedLight.enabled = ability != null;
            Hum(ability != null ? ability.held : null);
            if (ability == null)
            {
                loaded.Stop();
                return;
            }
            ParticleSystem.MainModule main = loaded.main;
            main.startColor = ability.color;
            loadedLight.color = ability.color;
            loaded.Play();
        }
    }
}
