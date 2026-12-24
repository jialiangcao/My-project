using System.Collections.Generic;
using Game.Combat;
using Game.Drugs;
using Game.Networking;
using Game.Player;
using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// A simple bot. It never moves, shoots or heals by itself: it only "presses buttons", like a
    /// person. So it follows every rule you do, and new weapons, drugs and maps mostly just work.
    ///
    /// It has two modes: Fight when it can see an opponent, and Explore when it can't.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Decide before the components that act on it, like PlayerInputReader.
    public class BotInput : PlayerControls
    {
        const string FightsKey = "BotFightsBack";
        const float FireAngle = 5f;      // Shoots once its aim is this close.
        const float BodyRadius = 0.4f;
        const float LookAhead = 1.6f;    // How far ahead it checks for walls.
        const float MaxClimb = 1f;       // Ignores goals higher than this: it can't plan a route up.
        const float GoalTimeout = 7f;
        const float AlertTime = 2f;

        // Directions to try when something is in the way, from straight on to nearly backwards.
        static readonly float[] DetourAngles = { 0f, 35f, 70f, 105f, 140f };

        [SerializeField] BotSettings settings;
        [SerializeField] PlayerLook look;
        [SerializeField] Transform eyes;

        NetworkPlayer self;
        WeaponController weapon;
        DrugSystem drugs;
        LayerMask wallLayers;

        float seenFor;
        float alertUntil;
        Vector3 aimOffset;
        float nextAimOffsetTime;
        bool isBursting;
        float nextBurstChangeTime;
        float strafeSide = 1f;
        float nextStrafeTime;
        float nextDrugTime;

        Vector3 goal;
        bool hasGoal;
        float goalEndTime;
        float detourSide = 1f;
        Vector3 lastCheckedPosition;
        float nextStuckCheckTime;

        public override bool IsHuman => false;

        /// <summary>Off makes every bot stand still, for target practice. Saved on this computer.</summary>
        public static bool FightsBack
        {
            get => PlayerPrefs.GetInt(FightsKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(FightsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        void Awake()
        {
            self = GetComponent<NetworkPlayer>();
            weapon = GetComponent<WeaponController>();
            drugs = GetComponent<DrugSystem>();
            wallLayers = Physics.DefaultRaycastLayers & ~(1 << gameObject.layer); // All but players.
        }

        void OnEnable() => self.Health.Changed += OnHealthChanged;

        void OnDisable()
        {
            self.Health.Changed -= OnHealthChanged;
            ReleaseAll();
        }

        void OnHealthChanged(int before, int after)
        {
            if (after < before) alertUntil = Time.time + AlertTime;
            if (after <= 0) hasGoal = false;
        }

        void Update()
        {
            ReleaseAll();
            if (!FightsBack || !self.Health.IsAlive)
            {
                seenFor = 0f;
                return;
            }

            NetworkPlayer opponent = FindOpponent();
            if (opponent != null && CanSee(opponent)) Fight(opponent);
            else Explore(opponent);
        }

        // ---------------------------------------------------------------- Seeing

        NetworkPlayer FindOpponent()
        {
            NetworkPlayer closest = null;
            float closestDistance = float.MaxValue;
            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                if (player == self || !player.Health.IsAlive) continue;
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance >= closestDistance) continue;
                closestDistance = distance;
                closest = player;
            }
            return closest;
        }

        bool CanSee(NetworkPlayer opponent)
        {
            Vector3 toOpponent = opponent.BodyCenter - eyes.position;
            bool inView = Vector3.Angle(eyes.forward, toOpponent) <= settings.viewAngle * 0.5f;
            if (!inView && Time.time > alertUntil) return false;
            return !Physics.Linecast(eyes.position, opponent.BodyCenter, wallLayers, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- Fight

        void Fight(NetworkPlayer opponent)
        {
            seenFor += Time.deltaTime;
            SetGoal(opponent.transform.position); // Where to look first if we lose sight of them.

            AimAndShoot(opponent.BodyCenter);
            Strafe(opponent.transform.position);
            if (settings.usesDrugs) TryUseDrug();
        }

        void AimAndShoot(Vector3 target)
        {
            if (Time.time >= nextAimOffsetTime)
            {
                nextAimOffsetTime = Time.time + 0.4f;
                float missDistance = Mathf.Tan(settings.aimError * Mathf.Deg2Rad)
                                   * Vector3.Distance(eyes.position, target);
                aimOffset = Random.insideUnitSphere * missDistance;
            }

            float angleLeft = look.AimTowards(target + aimOffset, settings.turnSpeed * Time.deltaTime);

            if (Time.time >= nextBurstChangeTime)
            {
                isBursting = !isBursting;
                nextBurstChangeTime = Time.time + RandomIn(isBursting ? settings.burstTime : settings.pauseTime);
            }

            bool shoot = isBursting && seenFor >= settings.reactionTime && angleLeft <= FireAngle;
            FireHeld = FirePressed = shoot; // Both, so it works with any kind of weapon.
        }

        void Strafe(Vector3 opponentPosition)
        {
            if (Time.time >= nextStrafeTime)
            {
                nextStrafeTime = Time.time + RandomIn(settings.strafeTime);
                strafeSide = -strafeSide;
                JumpPressed = Random.value < settings.jumpChance;
            }

            Vector3 toOpponent = Flat(opponentPosition - transform.position);
            float tooFar = toOpponent.magnitude - settings.preferredDistance;
            float approach = Mathf.Clamp(tooFar / 2f, -1f, 1f); // Forward if too far, back if too close.
            Vector3 forward = toOpponent.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeSide;
            MoveInDirection(forward * approach + side);
        }

        void TryUseDrug()
        {
            if (Time.time < nextDrugTime) return;
            nextDrugTime = Time.time + 2f;

            for (int slot = 0; slot < DrugSystem.SlotCount; slot++)
            {
                DrugDefinition drug = drugs.GetCarried(slot);
                if (drug == null || drugs.Meter + drug.meterCost > drugs.Settings.overdoseAbove) continue;
                if (slot == 0) UseDrug1Pressed = true;
                else UseDrug2Pressed = true;
                return;
            }
        }

        // ---------------------------------------------------------------- Explore

        void Explore(NetworkPlayer opponent)
        {
            seenFor = 0f;
            ReloadPressed = weapon.Ammo < weapon.Weapon.magazineSize / 2;

            bool arrived = hasGoal && Flat(goal - transform.position).magnitude < 0.8f;
            if (!hasGoal || arrived || Time.time >= goalEndTime) PickGoal(opponent);
            if (!hasGoal) return;

            Vector3 direction = MoveInDirection(Flat(goal - transform.position));
            look.AimTowards(eyes.position + direction * 5f, settings.turnSpeed * Time.deltaTime);
            CheckIfStuck(opponent);
        }

        /// <summary>Usually near the opponent. Otherwise a random drug to collect, or a spawn point.</summary>
        void PickGoal(NetworkPlayer opponent)
        {
            if (opponent != null && Random.value < settings.huntChance)
            {
                Vector2 error = Random.insideUnitCircle * settings.huntError;
                SetGoal(opponent.transform.position + new Vector3(error.x, 0f, error.y));
                return;
            }

            var options = new List<Vector3>();
            bool hasFreeSlot = drugs.GetCarried(0) == null || drugs.GetCarried(1) == null;
            if (settings.usesDrugs && hasFreeSlot)
                foreach (DrugPickup pickup in FindObjectsByType<DrugPickup>())
                    if (pickup.IsAvailable) options.Add(pickup.transform.position);

            var spawns = FindAnyObjectByType<SpawnPoints>();
            for (int i = 0; i < spawns.Count; i++) options.Add(spawns.Get(i).position);

            options.RemoveAll(option => option.y - transform.position.y > MaxClimb
                                     || Flat(option - transform.position).magnitude < 2f);
            hasGoal = false;
            if (options.Count > 0) SetGoal(options[Random.Range(0, options.Count)]);
        }

        void SetGoal(Vector3 position)
        {
            goal = position;
            hasGoal = true;
            goalEndTime = Time.time + GoalTimeout;
        }

        void CheckIfStuck(NetworkPlayer opponent)
        {
            if (Time.time < nextStuckCheckTime) return;
            nextStuckCheckTime = Time.time + 0.6f;

            if (Vector3.Distance(transform.position, lastCheckedPosition) < 0.5f)
            {
                JumpPressed = true;
                detourSide = -detourSide;
                PickGoal(opponent);
            }
            lastCheckedPosition = transform.position;
        }

        // ---------------------------------------------------------------- Moving

        /// <summary>
        /// Walks that way, going around anything in front. It feels its way with short checks instead
        /// of a prepared map, so nothing needs updating when the arena changes.
        /// </summary>
        Vector3 MoveInDirection(Vector3 wanted)
        {
            wanted = Flat(wanted).normalized;
            Vector3 direction = FindClearDirection(wanted);

            // Turn a direction in the world into "forward" and "sideways" for the way we're facing.
            Move = new Vector2(Vector3.Dot(direction, transform.right), Vector3.Dot(direction, transform.forward));
            return direction;
        }

        Vector3 FindClearDirection(Vector3 wanted)
        {
            foreach (float angle in DetourAngles)
            {
                Vector3 preferred = Quaternion.Euler(0f, angle * detourSide, 0f) * wanted;
                if (IsClear(preferred)) return preferred;

                Vector3 other = Quaternion.Euler(0f, -angle * detourSide, 0f) * wanted;
                if (!IsClear(other)) continue;
                detourSide = -detourSide; // Stay on this side, instead of switching back and forth.
                return other;
            }
            return wanted;
        }

        bool IsClear(Vector3 direction)
        {
            Vector3 chest = transform.position + Vector3.up * 0.8f;
            bool blocked = Physics.SphereCast(chest, BodyRadius, direction, out RaycastHit hit, LookAhead,
                                              wallLayers, QueryTriggerInteraction.Ignore);
            return !blocked || hit.normal.y > 0.7f; // A gentle slope is a ramp, not a wall.
        }

        static Vector3 Flat(Vector3 vector) => new(vector.x, 0f, vector.z);

        static float RandomIn(Vector2 range) => Random.Range(range.x, range.y);
    }
}
