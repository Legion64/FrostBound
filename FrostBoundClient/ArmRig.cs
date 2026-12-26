using UnityEngine;

namespace FrostBound;

// Two-bone reach shared by the match and rifle poses.
internal sealed class ArmRig
{
    internal readonly Transform Upper, Hand;
    readonly Transform elbow;
    internal bool Valid => Upper && elbow && Hand;

    internal ArmRig(Animator animator, bool left)
    {
        Upper = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
        elbow = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
        Hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
    }

    internal void Reach(Vector3 wrist, Quaternion palm, Vector3 pole, float weight)
    {
        Vector3 a = elbow.position - Upper.position, b = Hand.position - elbow.position;
        Vector3 reach = wrist - Upper.position;
        if (reach.sqrMagnitude < .0001f || a.magnitude < .01f || b.magnitude < .01f) return;
        var (along, outward) = MatchMotion.Elbow(a.magnitude, b.magnitude, reach.magnitude);
        Vector3 bend = Vector3.ProjectOnPlane(pole, reach).normalized;
        Vector3 target = reach.normalized * along + bend * outward;
        Quaternion upperStart = Upper.localRotation, lowerStart = elbow.localRotation, handStart = Hand.localRotation;
        Upper.rotation = Quaternion.FromToRotation(a, target) * Upper.rotation;
        elbow.rotation = Quaternion.FromToRotation(Hand.position - elbow.position, wrist - elbow.position) * elbow.rotation;
        Hand.rotation = palm;
        Upper.localRotation = Quaternion.Slerp(upperStart, Upper.localRotation, weight);
        elbow.localRotation = Quaternion.Slerp(lowerStart, elbow.localRotation, weight);
        Hand.localRotation = Quaternion.Slerp(handStart, Hand.localRotation, weight);
    }
}
