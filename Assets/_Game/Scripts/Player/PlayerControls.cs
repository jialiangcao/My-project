using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// What a player wants to do right now. Movement, weapons and drugs read only this, so they don't
    /// care who decides: PlayerInputReader fills it in from your keys, BotInput from simple rules.
    /// </summary>
    public abstract class PlayerControls : MonoBehaviour
    {
        /// <summary>False for bots, which have no camera, mouse or screen.</summary>
        public abstract bool IsHuman { get; }

        /// <summary>x = strafe, y = forward. Length is at most 1.</summary>
        public Vector2 Move { get; protected set; }

        /// <summary>Mouse movement this frame, in pixels.</summary>
        public Vector2 LookDelta { get; protected set; }

        /// <summary>Gamepad stick position, from -1 to 1.</summary>
        public Vector2 LookStick { get; protected set; }

        // "Pressed" is true only during the frame it was pressed. "Held" stays true while it's down.
        public bool JumpPressed { get; protected set; }
        public bool SlidePressed { get; protected set; }
        public bool SlideHeld { get; protected set; }
        public bool FirePressed { get; protected set; }
        public bool FireHeld { get; protected set; }
        public bool ReloadPressed { get; protected set; }
        public bool UseDrug1Pressed { get; protected set; }
        public bool UseDrug2Pressed { get; protected set; }

        /// <summary>Let go of everything.</summary>
        protected void ReleaseAll()
        {
            Move = LookDelta = LookStick = Vector2.zero;
            JumpPressed = SlidePressed = SlideHeld = false;
            FirePressed = FireHeld = ReloadPressed = false;
            UseDrug1Pressed = UseDrug2Pressed = false;
        }
    }
}
