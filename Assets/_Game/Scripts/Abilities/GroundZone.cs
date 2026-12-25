using Game.Combat;
using Game.Visuals;
using Unity.Netcode;
using UnityEngine;

namespace Game.Abilities
{
    /// <summary>
    /// A circle on the floor that hurts the caster's opponents. A storm hits once per second; a bomb
    /// hits once, at the end. The host creates it and deals the damage; everyone else only sees it.
    /// </summary>
    public class GroundZone : NetworkBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("Off: hits every second. On: hits once, when its time runs out.")]
        [SerializeField] bool explodes;
        [Tooltip("Optional. Grows to fill the circle as time runs out.")]
        [SerializeField] Transform fuse;
        [Tooltip("Optional. Appears when it explodes.")]
        [SerializeField] OneShotEffect blast;
        [Tooltip("Everything you see. Fades away after the circle itself is gone.")]
        [SerializeField] AppearingEffect looks;

        [Tooltip("Parts to tint, so you can tell your own from one that hurts you.")]
        [SerializeField] Renderer[] tinted;
        [SerializeField] Color yours = new(0.35f, 0.6f, 1f, 0.35f);
        [SerializeField] Color enemys = new(1f, 0.25f, 0.2f, 0.35f);

        readonly NetworkVariable<ulong> casterId = new();
        readonly NetworkVariable<float> lifetime = new();
        float spawnTime;

        // Host only.
        Health caster;
        AbilityDefinition ability;
        readonly SecondTimer hits = new();

        /// <summary>The network id of the player who made it.</summary>
        public ulong CasterId => casterId.Value;

        float Age => Time.time - spawnTime;

        /// <summary>Host only. Call once, straight after creating it.</summary>
        public void Begin(AbilityDefinition what, NetworkObject castBy)
        {
            ability = what;
            caster = castBy.GetComponent<Health>();

            // The prefab is 1 metre in radius. Its size is sent to everyone when it spawns.
            transform.localScale = new Vector3(what.radius, 1f, what.radius);
            NetworkObject.Spawn(destroyWithScene: true);
        }

        public override void OnNetworkSpawn()
        {
            spawnTime = Time.time;
            if (IsServer)
            {
                // Sent along with the zone itself.
                casterId.Value = caster.NetworkObjectId;
                lifetime.Value = ability.duration;
                if (!explodes) hits.Start(ability.duration);
            }

            NetworkObject you = NetworkManager.LocalClient?.PlayerObject;
            bool isYours = you != null && you.NetworkObjectId == casterId.Value;
            var block = new MaterialPropertyBlock(); // Changes this copy's color, not the material's.
            block.SetColor(BaseColor, isYours ? yours : enemys);
            foreach (Renderer part in tinted) part.SetPropertyBlock(block);
            looks.Show(true);
        }

        public override void OnNetworkDespawn()
        {
            // A new round also removes bombs, long before they're due. Those don't go off.
            bool wasDue = Age > lifetime.Value - 0.3f;
            if (blast != null && wasDue) blast.Spawn(transform.position, Quaternion.LookRotation(Vector3.up), transform.localScale.x);
            looks.LetGo();
        }

        void Update()
        {
            if (!IsSpawned) return;

            if (fuse != null)
            {
                float size = Mathf.Clamp01(Age / lifetime.Value);
                fuse.localScale = new Vector3(size, 1f, size);
            }
            if (!IsServer) return;

            if (explodes)
            {
                if (Age < lifetime.Value) return;
                HurtEveryoneInside();
                NetworkObject.Despawn();
            }
            else if (hits.Tick())
            {
                HurtEveryoneInside();
                if (hits.IsDone) NetworkObject.Despawn();
            }
        }

        void HurtEveryoneInside() => AreaDamage.Hit(transform.position, ability.radius, ability.amount, caster);
    }
}
