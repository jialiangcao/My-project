using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// A part of a player that can be shot. Its collider is a trigger, so it never blocks movement;
    /// the CharacterController does that. Bullets look only for these.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] bool isHead;

        public bool IsHead => isHead;
        public Health Owner { get; private set; }

        void Awake() => Owner = GetComponentInParent<Health>();
    }
}
