using System.Collections.Generic;
using Game.Combat;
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
        [SerializeField] PlayerControls input;
        [SerializeField] PlayerLook look;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerStance stance;
        [SerializeField] Health health;
        [SerializeField] GameObject cameraObject;
        [SerializeField] GameObject gun;
        [SerializeField] Renderer[] bodyRenderers;

        static readonly List<NetworkPlayer> all = new();

        /// <summary>Everyone in the match, including bots.</summary>
        public static IReadOnlyList<NetworkPlayer> All => all;

        public Health Health => health;
        public Vector3 BodyCenter => transform.position + controller.center;

        // A NetworkVariable copies itself to everyone when it changes. Only the owner may write it.
        readonly NetworkVariable<bool> isSliding = new(writePerm: NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> aimPitch = new(writePerm: NetworkVariableWritePermission.Owner);

        public override void OnNetworkSpawn()
        {
            all.Add(this);
            name = !input.IsHuman ? "Bot" : $"Player {OwnerClientId}{(IsOwner ? " (you)" : "")}";
            health.Changed += OnHealthChanged;
            ShowAlive(health.IsAlive);

            if (!IsOwner) return;

            if (!input.IsHuman)
            {
                input.enabled = true; // A bot runs on the host, and needs no camera or mouse.
                return;
            }

            cameraObject.SetActive(true);
            SetControlsEnabled(true);

            // Your camera is inside your own body, so keep only its shadow.
            foreach (Renderer part in bodyRenderers)
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        public override void OnNetworkDespawn()
        {
            all.Remove(this);
            health.Changed -= OnHealthChanged;
            if (IsOwner && input.IsHuman) SetControlsEnabled(false); // Also frees the mouse cursor.
        }

        void OnHealthChanged(int before, int after)
        {
            if (before > 0 != after > 0) ShowAlive(after > 0);
        }

        /// <summary>
        /// Dead players disappear and can't move or be hit, but can still look around.
        /// </summary>
        void ShowAlive(bool alive)
        {
            // A CharacterController remembers where it was switched on, and would drag the player
            // back there. So it stays off in the prefab, and while dead, until we're at a spawn point.
            controller.enabled = alive;
            motor.enabled = alive && IsOwner;
            gun.SetActive(alive);
            foreach (Renderer part in bodyRenderers)
                part.enabled = alive;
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
            if (IsOwner)
            {
                // These are only sent when they change.
                isSliding.Value = motor.IsSliding;
                aimPitch.Value = Mathf.Round(look.Pitch);
            }
            else
            {
                look.ShowPitch(Mathf.LerpAngle(look.Pitch, aimPitch.Value, 20f * Time.deltaTime));
            }
            stance.IsLow = isSliding.Value;
        }
    }
}
