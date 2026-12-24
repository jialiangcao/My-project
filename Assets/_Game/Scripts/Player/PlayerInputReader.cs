using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// The only class that knows about keys, mice and gamepads. Everything else reads
    /// PlayerControls. This component is enabled only on the player you control.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Run before the components that read this input.
    public class PlayerInputReader : PlayerControls
    {
        [SerializeField] InputActionAsset actions;

        InputActionAsset ownActions;
        InputActionMap playerMap;
        InputAction move, look, jump, slide, fire, reload, useDrug1, useDrug2;

        public override bool IsHuman => true;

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
            useDrug1 = playerMap.FindAction("UseDrug1", throwIfNotFound: true);
            useDrug2 = playerMap.FindAction("UseDrug2", throwIfNotFound: true);
        }

        void OnEnable() => playerMap.Enable();

        void OnDisable()
        {
            playerMap.Disable();
            ReleaseAll();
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
            UseDrug1Pressed = useDrug1.WasPressedThisFrame();
            UseDrug2Pressed = useDrug2.WasPressedThisFrame();

            // A mouse reports distance moved; a stick reports a position being held.
            // PlayerLook has to treat them differently, so keep them apart.
            Vector2 lookValue = look.ReadValue<Vector2>();
            bool isMouse = look.activeControl?.device is Pointer;
            LookDelta = isMouse ? lookValue : Vector2.zero;
            LookStick = isMouse ? Vector2.zero : lookValue;
        }
    }
}
