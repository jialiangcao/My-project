using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// The only class that knows about keys, mice and gamepads. Everything else reads these
    /// properties. Once networked, this component is enabled only on the player you control.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Run before the components that read this input.
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;

        InputActionAsset ownActions;
        InputActionMap playerMap;
        InputAction move, look, jump, slide, fire, reload;

        /// <summary>x = strafe, y = forward. Length is at most 1.</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Mouse movement this frame, in pixels.</summary>
        public Vector2 LookDelta { get; private set; }

        /// <summary>Gamepad stick position, from -1 to 1.</summary>
        public Vector2 LookStick { get; private set; }

        /// <summary>True only during the frame jump was pressed.</summary>
        public bool JumpPressed { get; private set; }

        /// <summary>True only during the frame slide was pressed.</summary>
        public bool SlidePressed { get; private set; }

        /// <summary>True for as long as slide is held down.</summary>
        public bool SlideHeld { get; private set; }

        public bool FireHeld { get; private set; }
        public bool FirePressed { get; private set; }
        public bool ReloadPressed { get; private set; }

        void Awake()
        {
            // Use a private copy, so disabling one player's input never disables another's.
            ownActions = Instantiate(actions);
            playerMap = ownActions.FindActionMap("Player", throwIfNotFound: true);
            move = playerMap.FindAction("Move", throwIfNotFound: true);
            look = playerMap.FindAction("Look", throwIfNotFound: true);
            jump = playerMap.FindAction("Jump", throwIfNotFound: true);
            slide = playerMap.FindAction("Crouch", throwIfNotFound: true);
            fire = playerMap.FindAction("Attack", throwIfNotFound: true);
            reload = playerMap.FindAction("Reload", throwIfNotFound: true);
        }

        void OnEnable() => playerMap.Enable();

        void OnDisable()
        {
            playerMap.Disable();
            Move = LookDelta = LookStick = Vector2.zero;
            JumpPressed = SlidePressed = SlideHeld = false;
            FireHeld = FirePressed = ReloadPressed = false;
        }

        void OnDestroy() => Destroy(ownActions);

        void Update()
        {
            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            JumpPressed = jump.WasPressedThisFrame();
            SlidePressed = slide.WasPressedThisFrame();
            SlideHeld = slide.IsPressed();
            FireHeld = fire.IsPressed();
            FirePressed = fire.WasPressedThisFrame();
            ReloadPressed = reload.WasPressedThisFrame();

            // A mouse reports distance moved; a stick reports a position being held.
            // PlayerLook has to treat them differently, so keep them apart.
            Vector2 lookValue = look.ReadValue<Vector2>();
            bool isMouse = look.activeControl?.device is Pointer;
            LookDelta = isMouse ? lookValue : Vector2.zero;
            LookStick = isMouse ? Vector2.zero : lookValue;
        }
    }
}
