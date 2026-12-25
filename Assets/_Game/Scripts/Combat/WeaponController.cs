using System;
using Game.Abilities;
using Game.Player;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Combat
{
    /// <summary>
    /// Firing: one shot per click, with unlimited ammo. It has two halves:
    /// - Owner: reacts to input at once, works out what was hit, and reports it to the host.
    /// - Host: checks the report is believable, then applies the damage.
    /// The shooter's view decides what was hit because everyone sees opponents slightly in the past.
    /// If the host aimed for you, shots that looked perfect on your screen would miss.
    ///
    /// If an ability is loaded, the shot carries it as well as doing its normal damage.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(ShotEffects), typeof(AbilitySystem))]
    public class WeaponController : NetworkBehaviour
    {
        // How much network delay the host forgives. Bigger is kinder to laggy players and to cheaters.
        const float PositionTolerance = 3f;
        const float TimingTolerance = 0.25f;

        // A click this many seconds too early still counts, so clicking fast never loses shots.
        const float ClickBuffer = 0.1f;

        // Shared by everyone, so shooting doesn't create garbage. Enough for every part of four players.
        static readonly RaycastHit[] hits = new RaycastHit[64];

        [SerializeField] WeaponDefinition weapon;
        [SerializeField] PlayerControls input;
        [SerializeField] PlayerLook look;
        [SerializeField] Transform aim;
        [Tooltip("What bullets can hit: everything except the Player layer, which is only for bumping into. Hitboxes have their own layer.")]
        [SerializeField] LayerMask wallLayers;

        Health health;
        ShotEffects effects;
        AbilitySystem abilities;
        StatusEffects status;

        // Owner's side.
        float nextShotTime;
        float clickExpiresAt = float.NegativeInfinity;

        // Host's side: its own count, so a modified game can't fire faster.
        float hostNextShotTime;

        /// <summary>Runs for the shooter when the host confirms a hit: (was a kill, was a headshot).</summary>
        public event Action<bool, bool> HitConfirmed;

        void Awake()
        {
            health = GetComponent<Health>();
            effects = GetComponent<ShotEffects>();
            abilities = GetComponent<AbilitySystem>();
            status = GetComponent<StatusEffects>();
        }

        // ---------------------------------------------------------------- Owner

        void Update()
        {
            if (!IsSpawned || !IsOwner || !health.IsAlive || !status.CanAct) return;

            if (input.FirePressed) clickExpiresAt = Time.time + ClickBuffer;
            if (Time.time <= clickExpiresAt && Time.time >= nextShotTime) Fire();
        }

        void Fire()
        {
            clickExpiresAt = float.NegativeInfinity;

            // Count from when this shot was due, not from now, or a low frame rate slows the gun.
            float due = Mathf.Max(nextShotTime, Time.time - Time.deltaTime);
            nextShotTime = due + weapon.SecondsPerShot;

            Vector2 stray = Random.insideUnitCircle * weapon.spread;
            Vector3 direction = aim.rotation * Quaternion.Euler(stray.y, stray.x, 0f) * Vector3.forward;

            // Players' colliders otherwise only catch up with their movement every physics step.
            Physics.SyncTransforms();
            bool hitSomething = FindHit(direction, out RaycastHit hit, out Hitbox part);
            Vector3 end = hitSomething ? hit.point : aim.position + direction * weapon.range;
            Health target = part != null ? part.Owner : null;
            bool headshot = part != null && part.IsHead;

            effects.Play(end, hitSomething, abilities.Get(abilities.ArmedSlot));
            float side = Random.value < 0.5f ? -weapon.recoilSide : weapon.recoilSide;
            look.AddRecoil(weapon.recoilUp, side);

            // A reference to a player that didn't exist is "nothing hit".
            NetworkObjectReference targetReference = target != null ? target.NetworkObject : default(NetworkObjectReference);
            FireRpc(aim.position, end, hitSomething, targetReference, headshot);
        }

        /// <summary>The first wall or hitbox in the way. Part is null if it was a wall.</summary>
        bool FindHit(Vector3 direction, out RaycastHit first, out Hitbox part)
        {
            first = default;
            part = null;
            bool found = false;

            // The gun is held at your own chest, so your own hitboxes have to be skipped.
            int count = Physics.RaycastNonAlloc(aim.position, direction, hits, weapon.range, wallLayers,
                                                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                hits[i].collider.TryGetComponent(out Hitbox hitbox);
                if (hitbox != null ? hitbox.Owner == health : hits[i].collider.isTrigger) continue;
                if (found && hits[i].distance >= first.distance) continue;
                found = true;
                first = hits[i];
                part = hitbox;
            }
            return found;
        }

        // ---------------------------------------------------------------- Host

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void FireRpc(Vector3 origin, Vector3 end, bool hitSomething, NetworkObjectReference targetReference,
                     bool headshot)
        {
            if (!health.IsAlive || !status.CanAct || Time.time < hostNextShotTime - TimingTolerance) return;
            hostNextShotTime = Mathf.Max(hostNextShotTime, Time.time) + weapon.SecondsPerShot;

            int abilitySlot = abilities.TakeArmed(); // Used up even if the shot misses.
            ShowShotRpc(end, hitSomething, abilitySlot);
            if (!IsBelievableShot(origin, end)) return;

            Health target = FindTarget(targetReference, origin, end);
            if (target != null)
            {
                bool hurt = target.CanBeHurt;
                bool killed = target.TakeDamage(headshot ? weapon.headshotDamage : weapon.damage, OwnerClientId);
                if (hurt) HitConfirmedRpc(killed, headshot); // No hit marker on someone in an Ice Box.
                target.GetComponent<StatusEffects>().OnShotBy(status);
            }
            abilities.Land(abilitySlot, origin, end, target);
        }

        /// <summary>The player who was hit, or null if nobody was, or if it isn't believable.</summary>
        Health FindTarget(NetworkObjectReference reference, Vector3 origin, Vector3 end)
        {
            if (!reference.TryGet(out NetworkObject targetObject)) return null;
            if (!targetObject.TryGetComponent(out Health target)) return null;
            return IsBelievableHit(origin, end, target) ? target : null;
        }

        /// <summary>The shooter must be about where they say they were, and the shot within range.</summary>
        bool IsBelievableShot(Vector3 origin, Vector3 end) =>
            Vector3.Distance(origin, end) <= weapon.range + 1f
            && Vector3.Distance(origin, transform.position) <= PositionTolerance;

        bool IsBelievableHit(Vector3 origin, Vector3 end, Health target)
        {
            if (target == health || !target.IsAlive) return false;
            if (Vector3.Distance(end, target.transform.position) > PositionTolerance) return false;

            // No shooting through walls.
            return !Physics.Linecast(origin, end, wallLayers, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- Results

        /// <summary>Lets everyone else see the shot. The shooter already has.</summary>
        [Rpc(SendTo.NotOwner, InvokePermission = RpcInvokePermission.Server)]
        void ShowShotRpc(Vector3 end, bool hitSomething, int abilitySlot) =>
            effects.Play(end, hitSomething, abilities.Get(abilitySlot));

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void HitConfirmedRpc(bool killed, bool headshot) => HitConfirmed?.Invoke(killed, headshot);
    }
}
