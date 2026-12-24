using UnityEngine;

namespace FrostBoundClient;

// Apply the authored run cycle after Mecanim has evaluated the walk and equipment layers.
internal sealed class RunRig
{
    readonly Transform thigh, shin, foot, toes, arm, forearm, hand;

    internal RunRig(Animator animator, bool left)
    {
        Transform Bone(HumanBodyBones l, HumanBodyBones r) => animator.GetBoneTransform(left ? l : r);
        thigh = Bone(HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg);
        shin = Bone(HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg);
        foot = Bone(HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot);
        toes = Bone(HumanBodyBones.LeftToes, HumanBodyBones.RightToes);
        arm = Bone(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
        forearm = Bone(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm);
        hand = Bone(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
    }

    internal void Apply(RunCycle.Pose pose, Vector3 forward, float weight, bool freeHands)
    {
        if (!thigh || !shin || !foot) return;
        // Measure each segment before rotating its parent to avoid double blending.
        Vector3 leg = shin.position - thigh.position, calf = foot.position - shin.position;
        Quaternion ankle = foot.rotation;
        Vector3 toe = toes ? toes.position - foot.position : Vector3.zero;
        void Aim(Transform joint, Transform end, Vector3 original, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            Vector3 target = forward * Mathf.Sin(radians) - Vector3.up * Mathf.Cos(radians);
            joint.rotation = Quaternion.FromToRotation(end.position - joint.position,
                Vector3.Slerp(original.normalized, target, weight)) * joint.rotation;
        }
        Aim(thigh, shin, leg, pose.Thigh);
        Aim(shin, foot, calf, pose.Shin);
        foot.rotation = ankle;
        if (toes) Aim(foot, toes, toe, 76 - pose.ToeDown);
        if (!freeHands || !arm || !forearm || !hand) return;
        Vector3 lower = hand.position - forearm.position;
        Aim(arm, forearm, forearm.position - arm.position, pose.Arm);
        Aim(forearm, hand, lower, pose.Forearm);
    }
}
