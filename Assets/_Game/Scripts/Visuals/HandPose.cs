using UnityEngine;

namespace Game.Visuals
{
    /// <summary>
    /// How far each finger of one hand is bent, both on the gun and off it. It fits this gun and this
    /// character's skeleton, so a new gun needs new poses.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Hand Pose")]
    public class HandPose : ScriptableObject
    {
        [Tooltip("The finger bones, from the knuckle to the tip of each finger.")]
        [SerializeField] string[] boneNames = { };
        [Tooltip("Each bone's local rotation, in the same order.")]
        [SerializeField] Quaternion[] gripping = { }, open = { };

        public Quaternion[] Gripping => gripping;
        public Quaternion[] Open => open;

        public Transform[] FindFingers(Transform hand)
        {
            Transform[] all = hand.GetComponentsInChildren<Transform>(true);
            var fingers = new Transform[boneNames.Length];
            for (int i = 0; i < fingers.Length; i++)
                fingers[i] = System.Array.Find(all, bone => bone.name == boneNames[i]);
            return fingers;
        }
    }
}
