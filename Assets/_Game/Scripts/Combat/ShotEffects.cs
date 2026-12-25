using Game.Abilities;
using Game.Sounds;
using Game.Visuals;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// What a shot looks and sounds like: the gun kicks and throws out an empty casing, a bullet flies to where
    /// the shot landed, and stone chips or blood fly off there.
    /// </summary>
    public class ShotEffects : MonoBehaviour
    {
        [SerializeField] Transform muzzle;
        [Tooltip("Switched on for a moment. Turned at random each time, so no two look the same.")]
        [SerializeField] GameObject flash;
        [SerializeField, Min(0.01f)] float flashTime = 0.045f;
        [SerializeField] ParticleSystem smoke;
        [SerializeField] GunView gun;
        [SerializeField] Bullet bulletPrefab;
        [SerializeField] FallingProp casingPrefab;
        [Tooltip("Where empty casings come out. Forward is the way they fly.")]
        [SerializeField] Transform ejector;
        [SerializeField] OneShotEffect stoneImpact, bodyImpact;
        [Tooltip("Added when an ability is loaded into the shot, in its color.")]
        [SerializeField] OneShotEffect magicImpact;
        [SerializeField] LayerMask surfaces;
        [SerializeField] SoundCue shot;
        [Tooltip("Added when an ability is loaded into the shot.")]
        [SerializeField] SoundCue magicShot;

        float flashEnds;

        void Awake() => flash.SetActive(false);
        void OnDisable() => flash.SetActive(false);

        void Update()
        {
            if (flash.activeSelf && Time.time >= flashEnds) flash.SetActive(false);
        }

        /// <summary>Ability is the one loaded into this shot, or null.</summary>
        public void Play(Vector3 end, bool hitSomething, AbilityDefinition ability)
        {
            if (!isActiveAndEnabled) return;

            shot.Play(muzzle.position);
            if (ability != null) magicShot.Play(muzzle.position);
            gun.Kick();
            flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
            flash.SetActive(true);
            flashEnds = Time.time + flashTime;
            smoke.Emit(3);

            Vector3 direction = (end - muzzle.position).normalized;
            Color? color = ability != null ? ability.color : null;
            Bullet bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.LookRotation(direction));
            bullet.Fly(end, color, () =>
            {
                if (hitSomething) Land(end, direction, color);
            });

            FallingProp casing = Instantiate(casingPrefab, ejector.position, transform.rotation);
            casing.Throw(ejector.forward * Random.Range(1.8f, 2.8f) + Vector3.up * Random.Range(1f, 1.8f), Random.insideUnitSphere * 1500f);
        }

        void Land(Vector3 end, Vector3 direction, Color? ability)
        {
            // Look again at the same spot, to learn what it is and which way the surface faces.
            bool found = Physics.Raycast(end - direction * 0.4f, direction, out RaycastHit hit, 0.8f, surfaces,
                                         QueryTriggerInteraction.Collide);
            Quaternion outwards = Quaternion.LookRotation(found ? hit.normal : -direction);
            bool isBody = found && hit.collider.TryGetComponent(out Hitbox _);

            if (isBody) bodyImpact.Spawn(end, outwards);
            else if (found) stoneImpact.Spawn(hit.point, outwards); // Otherwise they already moved away.
            if (ability is Color color) magicImpact.Spawn(end, outwards, 1f, color);
        }
    }
}
