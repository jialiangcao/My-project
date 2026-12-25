using Game.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Moves a player to a spawn point. RoundManager decides when and where, on the host. The owner
    /// does the actual move, because each player controls their own position.
    /// </summary>
    [RequireComponent(typeof(NetworkTransform), typeof(CharacterController))]
    public class Respawner : NetworkBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerLook look;

        NetworkTransform networkTransform;
        CharacterController controller;

        void Awake()
        {
            networkTransform = GetComponent<NetworkTransform>();
            controller = GetComponent<CharacterController>();
        }

        /// <summary>Host only. Works on living and dead players.</summary>
        public void MoveTo(Transform spawn) => MoveToSpawnRpc(spawn.position, spawn.rotation);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void MoveToSpawnRpc(Vector3 position, Quaternion rotation)
        {
            // Both are already off for a dead player. For a living one, switching them off and on
            // makes the controller accept the new position, and the motor forget its speed.
            bool wasControlled = controller.enabled;
            bool wasMoving = motor.enabled;
            motor.enabled = false;
            controller.enabled = false;

            // Teleport, so other players don't see us slide across the map.
            networkTransform.Teleport(position, rotation, transform.localScale);
            look.ShowPitch(0f);

            controller.enabled = wasControlled;
            motor.enabled = wasMoving;
        }
    }
}
