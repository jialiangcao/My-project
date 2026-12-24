using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Player
{
    /// <summary>
    /// Every player exists on every computer. This decides which copy is yours: it switches on
    /// input, movement and the camera for that one only. Other copies just follow the network.
    /// Those components are switched off in the prefab, so nothing runs before we know.
    /// Position and turning are sent by the NetworkTransform on the same object.
    /// </summary>
    public class NetworkPlayer : NetworkBehaviour
    {
        [SerializeField] CharacterController controller;
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerLook look;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerStance stance;
        [SerializeField] GameObject cameraObject;
        [SerializeField] Renderer[] bodyRenderers;

        // A NetworkVariable copies itself to everyone when it changes. Only the owner may write it.
        readonly NetworkVariable<bool> isSliding = new(writePerm: NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            name = $"Player {OwnerClientId}{(IsOwner ? " (you)" : "")}";

            // A CharacterController remembers where it was switched on, and would drag the player
            // back there. So it stays off in the prefab until we're at the spawn point.
            controller.enabled = true;

            if (!IsOwner) return;

            motor.enabled = true;
            cameraObject.SetActive(true);
            SetControlsEnabled(true);

            // Your camera is inside your own body, so keep only its shadow.
            foreach (Renderer part in bodyRenderers)
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) SetControlsEnabled(false); // Also frees the mouse cursor.
        }

        /// <summary>
        /// Turned off while a menu is open. Movement keeps running, so you still fall and stop
        /// normally: an online game can't pause.
        /// </summary>
        public void SetControlsEnabled(bool on)
        {
            input.enabled = on;
            look.enabled = on;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) isSliding.Value = motor.IsSliding; // Only sent when it changes.
            stance.IsLow = isSliding.Value;
        }
    }
}
