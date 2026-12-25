using System;
using Game.Abilities;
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
        InputAction move, look, jump, crouch, walk, fire;
        InputAction[] abilities; // One per hotbar slot.

        public override bool IsHuman => true;

        void Awake()
        {
            // Use a private copy, so disabling one player's input never disables another's.
            ownActions = Instantiate(actions);
            playerMap = ownActions.FindActionMap("Player", throwIfNotFound: true);
            move = playerMap.FindAction("Move", throwIfNotFound: true);
            look = playerMap.FindAction("Look", throwIfNotFound: true);
            jump = playerMap.FindAction("Jump", throwIfNotFound: true);
            crouch = playerMap.FindAction("Crouch", throwIfNotFound: true);
            walk = playerMap.FindAction("Walk", throwIfNotFound: true);
            fire = playerMap.FindAction("Attack", throwIfNotFound: true);
            abilities = new InputAction[Loadout.SlotCount];
            for (int i = 0; i < abilities.Length; i++)
                abilities[i] = playerMap.FindAction($"Ability{i + 1}", throwIfNotFound: true);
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
            CrouchHeld = crouch.IsPressed();
            WalkHeld = walk.IsPressed();
            FirePressed = fire.WasPressedThisFrame();
            AbilityPressed = Array.FindIndex(abilities, ability => ability.WasPressedThisFrame());

            // A mouse reports distance moved; a stick reports a position being held.
            // PlayerLook has to treat them differently, so keep them apart.
            Vector2 lookValue = look.ReadValue<Vector2>();
            bool isMouse = look.activeControl?.device is Pointer;
            LookDelta = isMouse ? lookValue : Vector2.zero;
            LookStick = isMouse ? Vector2.zero : lookValue;
        }
    }
}
