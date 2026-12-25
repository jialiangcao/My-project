using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Aiming. Left/right turns the whole body; up/down tilts only the camera, so looking up
    /// never tips the body over. Also locks the mouse cursor while playing.
    /// </summary>
    [DefaultExecutionOrder(-50)] // After input, before PlayerMotor, so movement uses the new facing.
    public class PlayerLook : MonoBehaviour
    {
        [Tooltip("The object at eye height that holds the camera.")]
        [SerializeField] Transform cameraPivot;
        [Tooltip("Degrees turned per pixel of mouse movement, before the player's own sensitivity setting.")]
        [SerializeField, Min(0f)] float mouseSensitivity = 0.1f;
        [Tooltip("Degrees turned per second with the stick fully held.")]
        [SerializeField, Min(0f)] float stickSpeed = 180f;
        [SerializeField, Range(0f, 90f)] float maxPitch = 89f;

        PlayerControls input;
        float pitch;

        /// <summary>Up/down angle in degrees. Positive is down.</summary>
        public float Pitch => pitch;

        void Awake() => input = GetComponent<PlayerControls>();

        void OnEnable() => SetCursorLocked(true);
        void OnDisable() => SetCursorLocked(false);

        void Update()
        {
            // Mouse movement is already "per frame"; only the stick needs deltaTime.
            Vector2 turn = input.LookDelta * (mouseSensitivity * LookSettings.Sensitivity)
                         + input.LookStick * (stickSpeed * Time.deltaTime);

            Turn(turn.x, turn.y);
        }

        /// <summary>Kicks the aim, as if the mouse had moved.</summary>
        public void AddRecoil(float up, float side) => Turn(side, up);

        /// <summary>For bots. Turns towards a point, and returns how many degrees are left.</summary>
        public float AimTowards(Vector3 point, float maxDegrees)
        {
            Vector3 angles = Quaternion.LookRotation(point - cameraPivot.position).eulerAngles;
            float yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, angles.y, maxDegrees);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            float targetPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -maxPitch, maxPitch);
            ShowPitch(Mathf.MoveTowards(pitch, targetPitch, maxDegrees));
            return Vector3.Angle(cameraPivot.forward, point - cameraPivot.position);
        }

        /// <summary>For opponents, whose aim arrives over the network.</summary>
        public void ShowPitch(float degrees)
        {
            pitch = degrees;
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Turn(float right, float up)
        {
            transform.Rotate(0f, right, 0f);
            ShowPitch(Mathf.Clamp(pitch - up, -maxPitch, maxPitch));
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
