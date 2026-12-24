using System;
using Game.Drugs;
using Game.Player;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Combat
{
    /// <summary>
    /// Firing and reloading. It has two halves:
    /// - Owner: reacts to input at once, works out what was hit, and reports it to the host.
    /// - Host: checks the report is believable, then applies the damage.
    /// The shooter's view decides what was hit because everyone sees opponents slightly in the past.
    /// If the host aimed for you, shots that looked perfect on your screen would miss.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(ShotEffects), typeof(PlayerStats))]
    public class WeaponController : NetworkBehaviour
    {
        // How much network delay the host forgives. Bigger is kinder to laggy players and to cheaters.
        const float PositionTolerance = 3f;
        const float TimingTolerance = 0.25f;

        [SerializeField] WeaponDefinition weapon;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerLook look;
        [SerializeField] Transform aim;
        [Tooltip("What stops bullets: everything except players.")]
        [SerializeField] LayerMask wallLayers;

        Health health;
        ShotEffects effects;
        PlayerStats stats;

        // Owner's side.
        float nextShotTime;
        float reloadEndTime;

        // Host's side: its own count, so a modified game can't fire faster or without ammo.
        int hostAmmo;
        float hostNextShotTime;
        float hostReloadEndTime;
        bool hostReloading;

        public WeaponDefinition Weapon => weapon;
        public int Ammo { get; private set; }
        public bool IsReloading { get; private set; }

        // The weapon's numbers after drugs. Both halves use these, so they agree.
        float SecondsPerShot => weapon.SecondsPerShot / stats.Get(Stat.FireRate);
        float ReloadTime => weapon.reloadTime / stats.Get(Stat.ReloadSpeed);

        /// <summary>Runs for the shooter when the host confirms a hit. True if it was a kill.</summary>
        public event Action<bool> HitConfirmed;

        void Awake()
        {
            health = GetComponent<Health>();
            effects = GetComponent<ShotEffects>();
            stats = GetComponent<PlayerStats>();
        }

        public override void OnNetworkSpawn()
        {
            Refill();
            health.Changed += OnHealthChanged;
        }

        public override void OnNetworkDespawn() => health.Changed -= OnHealthChanged;

        void OnHealthChanged(int before, int after)
        {
            if (before <= 0 && after > 0) Refill(); // Respawned.
        }

        void Refill()
        {
            Ammo = hostAmmo = weapon.magazineSize;
            IsReloading = hostReloading = false;
        }

        // ---------------------------------------------------------------- Owner

        void Update()
        {
            if (!IsSpawned || !IsOwner || !health.IsAlive) return;

            if (IsReloading && Time.time >= reloadEndTime)
            {
                IsReloading = false;
                Ammo = weapon.magazineSize;
            }

            bool wantsToFire = weapon.automatic ? input.FireHeld : input.FirePressed;
            bool wantsToReload = input.ReloadPressed || (wantsToFire && Ammo == 0);

            if (wantsToReload && !IsReloading && Ammo < weapon.magazineSize) StartReload();
            else if (wantsToFire && !IsReloading && Ammo > 0 && Time.time >= nextShotTime) Fire();
        }

        void StartReload()
        {
            IsReloading = true;
            reloadEndTime = Time.time + ReloadTime;
            ReloadRpc();
        }

        void Fire()
        {
            // Count from when this shot was due, not from now, or a low frame rate slows the gun.
            float due = Mathf.Max(nextShotTime, Time.time - Time.deltaTime);
            nextShotTime = due + SecondsPerShot;
            Ammo--;

            Vector2 stray = Random.insideUnitCircle * weapon.spread;
            Vector3 direction = aim.rotation * Quaternion.Euler(stray.y, stray.x, 0f) * Vector3.forward;

            // Players' colliders otherwise only catch up with their movement every physics step.
            Physics.SyncTransforms();
            bool hitSomething = Physics.Raycast(aim.position, direction, out RaycastHit hit, weapon.range,
                                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Vector3 end = hitSomething ? hit.point : aim.position + direction * weapon.range;
            Health target = hitSomething ? hit.collider.GetComponentInParent<Health>() : null;

            effects.Play(end, hitSomething);
            look.AddRecoil(weapon.recoilUp, Random.Range(-weapon.recoilSide, weapon.recoilSide));

            // A reference to a player that didn't exist is "nothing hit".
            NetworkObjectReference targetReference = target != null ? target.NetworkObject : default(NetworkObjectReference);
            FireRpc(aim.position, end, hitSomething, targetReference);
        }

        // ---------------------------------------------------------------- Host

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ReloadRpc()
        {
            if (!health.IsAlive || hostReloading) return;
            hostReloading = true;
            hostReloadEndTime = Time.time + ReloadTime;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void FireRpc(Vector3 origin, Vector3 end, bool hitSomething, NetworkObjectReference targetReference)
        {
            if (!health.IsAlive || !HostSpendAmmo()) return;

            ShowShotRpc(end, hitSomething);

            if (!targetReference.TryGet(out NetworkObject targetObject)) return;
            if (!targetObject.TryGetComponent(out Health target)) return;
            if (!IsBelievableHit(origin, end, target)) return;

            float damage = weapon.damage * stats.Get(Stat.DamageDealt)
                         * target.GetComponent<PlayerStats>().Get(Stat.DamageTaken);
            bool killed = target.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(damage)), OwnerClientId);
            HitConfirmedRpc(killed);
        }

        /// <summary>Returns false if this player shouldn't have been able to fire.</summary>
        bool HostSpendAmmo()
        {
            if (hostReloading && Time.time >= hostReloadEndTime - TimingTolerance)
            {
                hostReloading = false;
                hostAmmo = weapon.magazineSize;
            }

            bool tooFast = Time.time < hostNextShotTime - TimingTolerance;
            if (hostReloading || hostAmmo <= 0 || tooFast) return false;

            hostAmmo--;
            hostNextShotTime = Mathf.Max(hostNextShotTime, Time.time) + SecondsPerShot;
            return true;
        }

        bool IsBelievableHit(Vector3 origin, Vector3 end, Health target)
        {
            if (target == health || !target.IsAlive) return false;
            if (Vector3.Distance(origin, end) > weapon.range + 1f) return false;

            // Both players must be about where the shooter says they were.
            if (Vector3.Distance(origin, transform.position) > PositionTolerance) return false;
            if (Vector3.Distance(end, target.transform.position) > PositionTolerance) return false;

            // No shooting through walls.
            return !Physics.Linecast(origin, end, wallLayers, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- Results

        /// <summary>Lets everyone else see the shot. The shooter already has.</summary>
        [Rpc(SendTo.NotOwner, InvokePermission = RpcInvokePermission.Server)]
        void ShowShotRpc(Vector3 end, bool hitSomething) => effects.Play(end, hitSomething);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void HitConfirmedRpc(bool killed) => HitConfirmed?.Invoke(killed);
    }
}
