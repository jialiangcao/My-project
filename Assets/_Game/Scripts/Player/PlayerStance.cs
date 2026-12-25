using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Standing or crouched: how tall the collider that bumps into walls is, and the eye height.
    /// HumanoidBody bends the visible body to match. Sizes are Counter-Strike's.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerStance : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;
        [Tooltip("Metres. CS: 72 units standing, 54 crouched.")]
        [SerializeField, Min(0.8f)] float standHeight = 1.83f;
        [SerializeField, Min(0.8f)] float crouchHeight = 1.37f;
        [Tooltip("Metres. CS: 64 units standing, 46 crouched.")]
        [SerializeField, Min(0.1f)] float standEyes = 1.63f;
        [SerializeField, Min(0.1f)] float crouchEyes = 1.17f;
        [Tooltip("Seconds to crouch or stand up.")]
        [SerializeField, Min(0.01f)] float crouchTime = 0.2f;

        CharacterController controller;

        /// <summary>Set by NetworkPlayer, so opponents crouch on your screen too.</summary>
        public bool WantsCrouch { get; set; }

        /// <summary>Stays true after letting go if there's no room to stand.</summary>
        public bool IsCrouched { get; private set; }

        /// <summary>How far the eyes are below standing height right now, in metres. Changes smoothly.</summary>
        public float Drop => standEyes - cameraPivot.localPosition.y;

        void Awake() => controller = GetComponent<CharacterController>();

        void LateUpdate() // After every Update, so WantsCrouch is up to date.
        {
            if (WantsCrouch != IsCrouched && (WantsCrouch || HasRoomToStand()))
            {
                IsCrouched = WantsCrouch;
                controller.height = IsCrouched ? crouchHeight : standHeight;
                controller.center = Vector3.up * (controller.height * 0.5f); // Feet stay in place.
            }

            float speed = (standEyes - crouchEyes) / crouchTime;
            Vector3 eye = cameraPivot.localPosition;
            eye.y = Mathf.MoveTowards(eye.y, IsCrouched ? crouchEyes : standEyes, speed * Time.deltaTime);
            cameraPivot.localPosition = eye;
        }

        bool HasRoomToStand()
        {
            float radius = controller.radius;
            Vector3 headSphere = transform.position + Vector3.up * (controller.height - radius);
            return !Physics.SphereCast(headSphere, radius, Vector3.up, out _, standHeight - controller.height,
                                       Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
