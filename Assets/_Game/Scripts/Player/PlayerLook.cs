using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Aiming. Left/right turns the whole body; up/down tilts only the camera, so looking up
    /// never tips the body over. Also locks the mouse cursor while playing.
    /// </summary>
    [DefaultExecutionOrder(-50)] // After input, before PlayerMotor, so movement uses the new facing.
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerLook : MonoBehaviour
    {
        [Tooltip("The object at eye height that holds the camera.")]
        [SerializeField] Transform cameraPivot;
        [Tooltip("Degrees turned per pixel of mouse movement.")]
        [SerializeField, Min(0f)] float mouseSensitivity = 0.1f;
        [Tooltip("Degrees turned per second with the stick fully held.")]
        [SerializeField, Min(0f)] float stickSpeed = 180f;
        [SerializeField, Range(0f, 90f)] float maxPitch = 89f;

        PlayerInputReader input;
        float pitch;

        void Awake() => input = GetComponent<PlayerInputReader>();

        void OnEnable() => SetCursorLocked(true);
        void OnDisable() => SetCursorLocked(false);

        void Update()
        {
            // Mouse movement is already "per frame"; only the stick needs deltaTime.
            Vector2 turn = input.LookDelta * mouseSensitivity
                         + input.LookStick * (stickSpeed * Time.deltaTime);

            transform.Rotate(0f, turn.x, 0f);
            pitch = Mathf.Clamp(pitch - turn.y, -maxPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
