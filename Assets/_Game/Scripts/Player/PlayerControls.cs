using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// What a player wants to do right now. Movement, weapons and abilities read only this, so they don't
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
        public bool CrouchHeld { get; protected set; }
        public bool WalkHeld { get; protected set; }
        public bool FirePressed { get; protected set; }

        /// <summary>The hotbar slot pressed this frame, counting from 0, or -1 for none.</summary>
        public int AbilityPressed { get; protected set; } = -1;

        /// <summary>Let go of everything.</summary>
        protected void ReleaseAll()
        {
            Move = LookDelta = LookStick = Vector2.zero;
            JumpPressed = CrouchHeld = WalkHeld = false;
            FirePressed = false;
            AbilityPressed = -1;
        }
    }
}
