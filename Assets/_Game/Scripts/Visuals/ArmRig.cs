using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// Bends one arm so its hand reaches a point: "inverse kinematics". Two bones and the distance to
    /// the point make a triangle, so the law of cosines gives where the elbow goes.
    /// </summary>
    public class ArmRig
    {
        readonly Transform upper, lower, hand;
        readonly Quaternion handOffset;
        readonly Transform[] fingers;
        readonly Quaternion[] gripping, open;

        /// <summary>The arm must be in its T-pose, or any pose that has the fingers together.</summary>
        public ArmRig(Transform upper, Transform lower, Transform hand, Transform index, Transform middle, Transform little, bool isLeft, HandPose pose)
        {
            this.upper = upper;
            this.lower = lower;
            this.hand = hand;

            fingers = pose.FindFingers(hand);
            gripping = pose.Gripping;
            open = pose.Open;

            // Models point their bones any way they like. Work out which way this hand's fingers and
            // back are, so a grip can say "fingers forward, back of the hand to the right".
            Vector3 forward = middle.position - hand.position;
            Vector3 back = Vector3.Cross(forward, index.position - little.position) * (isLeft ? 1f : -1f);
            handOffset = Quaternion.Inverse(Quaternion.LookRotation(hand.InverseTransformDirection(forward),
                                                                    hand.InverseTransformDirection(back)));
        }

        /// <summary>Rotation: forward is where the fingers point, up is the back of the hand.</summary>
        public void Reach(Vector3 wrist, Quaternion rotation, Vector3 elbowTowards)
        {
            Vector3 root = upper.position;
            float upperLength = Vector3.Distance(root, lower.position);
            float lowerLength = Vector3.Distance(lower.position, hand.position);
            Vector3 toWrist = wrist - root;
            float distance = Mathf.Clamp(toWrist.magnitude, 0.05f, (upperLength + lowerLength) * 0.999f);
            Vector3 direction = toWrist.normalized;

            float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
            float outwards = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 elbow = root + direction * along + Vector3.ProjectOnPlane(elbowTowards, direction).normalized * outwards;

            upper.rotation = Quaternion.FromToRotation(lower.position - root, elbow - root) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, wrist - lower.position) * lower.rotation;
            hand.rotation = rotation * handOffset;
        }

        /// <summary>0 closes the fingers around the gun, 1 opens the hand.</summary>
        void Open(float amount)
        {
            for (int i = 0; i < fingers.Length; i++)
                fingers[i].localRotation = Quaternion.Slerp(gripping[i], open[i], amount);
        }

        /// <summary>Both hands on the gun, or the left one raised while casting.</summary>
        public static void Hold(ArmRig left, ArmRig right, Transform leftGrip, Transform rightGrip, GunView gun, Transform body)
        {
            float cast = gun.CastAmount;
            left.Reach(Vector3.Lerp(leftGrip.position, gun.CastPoint.position, cast),
                       Quaternion.Slerp(leftGrip.rotation, gun.CastPoint.rotation, cast), -body.up - body.right * 0.5f);
            right.Reach(rightGrip.position, rightGrip.rotation, -body.up + body.right * 0.7f);
            left.Open(cast);
            right.Open(0f);
        }
    }
}
