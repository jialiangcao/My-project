using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// The arms you see on your own gun. A separate pair on the camera, because your real body is
    /// hidden from you, and its shoulders wouldn't follow when you look up or down.
    /// </summary>
    [DefaultExecutionOrder(60)] // After GunView.
    public class ViewArms : MonoBehaviour
    {
        [SerializeField] GunView gun;
        [SerializeField] Transform leftGrip, rightGrip;
        [Tooltip("Upper arm, forearm, hand, then the first bones of the index, middle and little finger.")]
        [SerializeField] Transform[] left, right;
        [Tooltip("How the fingers close around the gun.")]
        [SerializeField] HandPose leftPose, rightPose;

        ArmRig leftArm, rightArm;
        Renderer[] parts;
        bool shown = true;

        void Awake()
        {
            parts = GetComponentsInChildren<Renderer>(true);
            leftArm = new ArmRig(left[0], left[1], left[2], left[3], left[4], left[5], true, leftPose);
            rightArm = new ArmRig(right[0], right[1], right[2], right[3], right[4], right[5], false, rightPose);
        }

        void LateUpdate()
        {
            bool holding = gun.isActiveAndEnabled;
            if (holding != shown)
            {
                shown = holding;
                foreach (Renderer part in parts) part.enabled = holding;
            }
            if (holding) ArmRig.Hold(leftArm, rightArm, leftGrip, rightGrip, gun, transform);
        }
    }
}
