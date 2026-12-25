using System.Collections.Generic;
using Game.Abilities;
using Game.Combat;
using Game.Networking;
using Game.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Bots
{
    /// <summary>
    /// A simple bot. It never moves, shoots or heals by itself: it only "presses buttons", like a
    /// person. So it follows every rule you do, and new weapons and maps mostly just work.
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
        const float GoalTimeout = 12f;
        const float AlertTime = 2f;

        // Directions to try when something is in the way, from straight on to nearly backwards.
        static readonly float[] DetourAngles = { 0f, 35f, 70f, 105f, 140f };

        [SerializeField] BotSettings settings;
        [SerializeField] PlayerLook look;
        [SerializeField] Transform eyes;

        NetworkPlayer self;
        AbilitySystem abilities;
        StatusEffects status;
        float opponentDistance;
        LayerMask wallLayers;

        float seenFor;
        float alertUntil;
        Vector3 aimOffset;
        float nextAimOffsetTime;
        bool isBursting;
        float nextBurstChangeTime;
        float strafeSide = 1f;
        float nextStrafeTime;
        float nextAbilityTime;

        Vector3 goal;
        bool hasGoal;
        NavMeshPath path;
        Vector3[] corners = { };
        int nextCorner;
        float nextPathTime;
        float goalEndTime;
        float detourSide = 1f;
        Vector3 lastCheckedPosition;
        float nextStuckCheckTime;
        int stuckChecks;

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
            abilities = GetComponent<AbilitySystem>();
            status = GetComponent<StatusEffects>();
            path = new NavMeshPath();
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
            if (status.Has(StatusType.Blind)) return false;
            Vector3 toOpponent = opponent.Chest - eyes.position;
            bool inView = Vector3.Angle(eyes.forward, toOpponent) <= settings.viewAngle * 0.5f;
            if (!inView && Time.time > alertUntil) return false;
            return !Physics.Linecast(eyes.position, opponent.Chest, wallLayers, QueryTriggerInteraction.Ignore);
        }

        // ---------------------------------------------------------------- Fight

        void Fight(NetworkPlayer opponent)
        {
            seenFor += Time.deltaTime;
            opponentDistance = Vector3.Distance(transform.position, opponent.transform.position);
            SetGoal(opponent.transform.position); // Where to look first if we lose sight of them.

            AimAndShoot(opponent.Chest);
            Strafe(opponent.transform.position);
            TryUseAbility(inFight: true);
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
            FirePressed = shoot; // Clicks every frame; the gun limits the speed.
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

        /// <summary>Uses a random ability that is ready and makes sense, then waits a while.</summary>
        void TryUseAbility(bool inFight)
        {
            if (!settings.usesAbilities || Time.time < nextAbilityTime) return;

            var options = new List<int>();
            for (int slot = 0; slot < abilities.SlotCount; slot++)
                if (abilities.CooldownLeft(slot) <= 0f && IsUseful(abilities.Get(slot), inFight))
                    options.Add(slot);
            if (options.Count == 0) return;

            AbilityPressed = options[Random.Range(0, options.Count)];
            nextAbilityTime = Time.time + RandomIn(settings.abilityPause);
        }

        bool IsUseful(AbilityDefinition ability, bool inFight)
        {
            if (ability.type == AbilityType.Heal) return self.Health.Current <= settings.healBelow;
            if (ability.type == AbilityType.IceBox) return self.Health.Current <= settings.iceBoxBelow;
            if (!inFight || seenFor < settings.reactionTime) return false;
            bool justHurt = Time.time < alertUntil;
            if (ability.type is AbilityType.Shield or AbilityType.Grasp) return justHurt;
            if (ability.type == AbilityType.Swords) return opponentDistance < 5f;
            if (ability.type == AbilityType.Chain && opponentDistance < 6f) return false;
            return abilities.ArmedSlot == AbilitySystem.None; // One loaded shot at a time.
        }

        // ---------------------------------------------------------------- Explore

        void Explore(NetworkPlayer opponent)
        {
            seenFor = 0f;
            TryUseAbility(inFight: false);

            Vector3 toGoal = goal - transform.position;
            bool arrived = hasGoal && Flat(toGoal).magnitude < 0.8f && Mathf.Abs(toGoal.y) < 1f;
            if (!hasGoal || arrived || Time.time >= goalEndTime) PickGoal(opponent);
            if (!hasGoal) return;

            Vector3 direction = WalkToGoal();
            look.AimTowards(eyes.position + direction * 5f, settings.turnSpeed * Time.deltaTime);
            CheckIfStuck(opponent);
        }

        /// <summary>Usually near the opponent. Otherwise a random spawn point.</summary>
        void PickGoal(NetworkPlayer opponent)
        {
            if (opponent != null && Random.value < settings.huntChance)
            {
                Vector2 error = Random.insideUnitCircle * settings.huntError;
                SetGoal(opponent.transform.position + new Vector3(error.x, 0f, error.y));
                return;
            }

            var options = new List<Vector3>();
            var spawns = FindAnyObjectByType<SpawnPoints>();
            for (int i = 0; i < spawns.Count; i++) options.Add(spawns.Get(i).position);

            options.RemoveAll(option => Vector3.Distance(option, transform.position) < 2f);
            hasGoal = false;
            if (options.Count > 0) SetGoal(options[Random.Range(0, options.Count)]);
        }

        void SetGoal(Vector3 position)
        {
            goal = BotNavigation.ClosestStandingPoint(position);
            hasGoal = true;
            nextPathTime = 0f; // Plan a new route.
            goalEndTime = Time.time + GoalTimeout;
        }

        void CheckIfStuck(NetworkPlayer opponent)
        {
            if (Time.time < nextStuckCheckTime) return;
            nextStuckCheckTime = Time.time + 0.6f;

            // Turning around also looks like standing still for a moment, so wait for a second check.
            bool barelyMoved = Vector3.Distance(transform.position, lastCheckedPosition) < 0.5f;
            stuckChecks = barelyMoved ? stuckChecks + 1 : 0;
            if (stuckChecks >= 2)
            {
                stuckChecks = 0;
                JumpPressed = true;
                detourSide = -detourSide;
                PickGoal(opponent);
            }
            lastCheckedPosition = transform.position;
        }

        // ---------------------------------------------------------------- Moving

        /// <summary>Follows a planned route. If there isn't one, heads straight there.</summary>
        Vector3 WalkToGoal()
        {
            if (Time.time >= nextPathTime)
            {
                nextPathTime = Time.time + 0.3f;
                corners = BotNavigation.FindPath(transform.position, goal, path) ? path.corners : new Vector3[0];
                nextCorner = 1; // Corner 0 is where we're standing.
            }
            if (corners.Length == 0) return MoveInDirection(goal - transform.position);

            while (nextCorner < corners.Length)
            {
                Vector3 toCorner = Flat(corners[nextCorner] - transform.position);
                if (toCorner.magnitude > 0.4f) return Walk(toCorner.normalized);
                nextCorner++;
            }
            return Walk(Flat(goal - transform.position).normalized);
        }

        /// <summary>Moves that way, going around anything in front. Used in a fight, where plans change fast.</summary>
        Vector3 MoveInDirection(Vector3 wanted) => Walk(FindClearDirection(Flat(wanted).normalized));

        Vector3 Walk(Vector3 direction)
        {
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
