using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Makes the player shorter while sliding: the collider (what can be hit and what bumps into
    /// things), the visible body, and the camera height.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerStance : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;
        [SerializeField] Transform body;
        [SerializeField, Min(0.8f)] float slideHeight = 1f;
        [Tooltip("How fast the camera moves between heights, in metres per second.")]
        [SerializeField, Min(0f)] float cameraSpeed = 6f;

        CharacterController controller;
        float standHeight, eyeGap;
        Vector3 standBodyScale;

        /// <summary>Set by NetworkPlayer, so opponents' bodies get lower on your screen too.</summary>
        public bool IsLow { get; set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            standHeight = controller.height;
            eyeGap = standHeight - cameraPivot.localPosition.y;
            standBodyScale = body.localScale;
        }

        void LateUpdate() // After every Update, so IsLow is up to date.
        {
            if (IsLow) SetHeight(slideHeight);
            else if (controller.height < standHeight && HasRoomToStand()) SetHeight(standHeight);

            Vector3 eye = cameraPivot.localPosition;
            eye.y = Mathf.MoveTowards(eye.y, controller.height - eyeGap, cameraSpeed * Time.deltaTime);
            cameraPivot.localPosition = eye;
        }

        void SetHeight(float height)
        {
            if (Mathf.Approximately(controller.height, height)) return;

            // Keep the feet in place: only the top moves.
            Vector3 middle = Vector3.up * (height * 0.5f);
            controller.height = height;
            controller.center = middle;
            body.localPosition = middle;
            body.localScale = Vector3.Scale(standBodyScale, new Vector3(1f, height / standHeight, 1f));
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
