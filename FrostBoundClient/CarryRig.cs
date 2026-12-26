using UnityEngine;
using static FrostBound.Comps.NetworkPlayer;

namespace FrostBound;

// Adjust the authored pose after locomotion and spine tilt. Leave the
// separate firearm aiming and interaction clips to the animator.
internal sealed class CarryRig
{
    readonly Transform arm, elbow, hand, leftHand;
    static readonly Vector3 palm = new(0, .09f, -.043f);
    readonly Animator animator;
    MatchRig? matches;
    ArmRig? support;
    BowRig? bow;
    float upper, lower, weight;

    internal void ReleaseBow() => bow?.Release();
    internal void Dispose() => bow?.Dispose();

    internal CarryRig(Animator animator)
    {
        this.animator = animator;
        arm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        elbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
    }

    // The controller routes equipment through Entry. Select that state directly
    // on an equip or a reactivated avatar, without replaying it on light changes.
    internal static void Equip(Animator animator, GearHandPose pose)
    {
        void Blend(string layerName, string state)
        {
            int layer = animator.GetLayerIndex(layerName);
            int hash = Animator.StringToHash(state);
            if (layer >= 0 && animator.HasState(layer, hash))
                animator.CrossFadeInFixedTime(hash, .14f, layer);
        }
        Blend("Fingers", pose switch
        {
            GearHandPose.Matches => "Fingers.Matches",
            GearHandPose.GenericHold or GearHandPose.Lantern => "Fingers.Hold",
            GearHandPose.Pistol => "Fingers.Revolver/Flaregun",
            _ => "Fingers.None"
        });
        Blend("Gear", pose switch
        {
            GearHandPose.Lantern => "Gear.Lantern",
            GearHandPose.Rifle => "Gear.RifleTake",
            GearHandPose.Bow => "Gear.Bow",
            _ => "Gear.NoGear"
        });
    }

    internal void Apply(Transform player, HeldGear item, GearHandPose pose, Comps.OtherPlayerGear? equipped,
        float tilt, bool available, float speed)
    {
        var visual = equipped?.LightVisual;
        if (pose != GearHandPose.Bow || !available) bow?.Reset();
        if (pose == GearHandPose.Rifle && equipped != null)
        {
            var rifle = equipped.transform;
            rifle.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(available ? 68 : 75, 0, 0);
            rifle.localPosition = available ? palm - rifle.localRotation * new Vector3(0, .19f, .29f)
                : new Vector3(-.23f, .32f, -.047f);
        }
        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0, tilt), -70f, 70f);
        if (item.Light == HandLight.Match) matches ??= new MatchRig(animator);
        if (matches != null && matches.Apply(player, item, visual, available, pitch))
        {
            weight = 0;
            return;
        }
        if (!arm || !elbow || !hand || !available)
        {
            weight = 0;
            return;
        }
        var target = item.Arm(pose, pitch);
        if (pose == GearHandPose.Rifle && equipped != null)
        {
            // Clear the stock by swinging the elbow about the shoulder-wrist
            // line. Keep the wrist in place and leave the aiming clip alone.
            var axis = hand.position - arm.position;
            var bend = Vector3.ProjectOnPlane(elbow.position - arm.position, axis);
            var pole = Vector3.ProjectOnPlane(player.right - Vector3.up, axis);
            var wrist = hand.rotation;
            float angle = Mathf.Clamp(Vector3.SignedAngle(bend, pole, axis), -45f, 45f);
            arm.rotation = Quaternion.AngleAxis(angle, axis) * arm.rotation;
            hand.rotation = wrist;
            // Preserve the open palm from the rifle clip. Across different
            // avatars its position can miss the fore-end by several inches.
            support ??= new ArmRig(animator, true);
            if (support.Valid)
            {
                var rest = equipped.transform.TransformPoint(new Vector3(0, .237f, .01f));
                support.Reach(rest - leftHand.TransformVector(palm), leftHand.rotation,
                    -player.right * .5f - Vector3.up, 1f);
            }
            weight = 0;
            return;
        }
        if (pose == GearHandPose.Bow && leftHand && equipped != null)
        {
            weight = 0;
            bow ??= new BowRig(animator, equipped.transform);
            bow.Apply(player, item, pitch);
            return;
        }
        if (item.Light == HandLight.Lantern)
        {
            weight = 0;
            visual?.Lantern?.Place(hand, player, speed, animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            return;
        }
        if (target == null && pose != GearHandPose.None) weight = 0;
        float blend = 1 - Mathf.Exp(-Time.deltaTime * 14f);
        if (target is { } angles)
        {
            upper = Mathf.Lerp(upper, angles.Upper, weight == 0 ? 1 : blend);
            lower = Mathf.Lerp(lower, angles.Lower, weight == 0 ? 1 : blend);
        }
        weight = Mathf.MoveTowards(weight, target.HasValue ? 1 : 0, Time.deltaTime * 5f);
        if (weight <= 0) return;

        Vector3 forward = player.forward, right = player.right;
        float sway = Mathf.Sin(Time.time * 2.5f) * 1.5f + Mathf.Clamp(speed, 0, 5) * .6f;
        Vector3 Direction(float degrees, float side)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return forward * Mathf.Sin(radians) - Vector3.up * Mathf.Cos(radians) + right * side;
        }
        void Bend(Transform joint, Transform end, Vector3 from, Vector3 to)
        {
            Vector3 direction = Vector3.Slerp(from.normalized, to.normalized, weight);
            joint.rotation = Quaternion.FromToRotation(end.position - joint.position, direction) * joint.rotation;
        }
        Vector3 forearm = hand.position - elbow.position;
        Bend(arm, elbow, elbow.position - arm.position, Direction(upper + sway, .24f));
        Bend(elbow, hand, forearm, Direction(lower - sway, -.25f));
        if (item.Name == "GEAR_RabbitCarcass" && equipped != null)
        {
            // The model lies on its side. Suspend it from the hind foot.
            var rabbit = equipped.transform;
            var rotation = Quaternion.LookRotation(Vector3.up - forward * .62f, right);
            var foot = Vector3.Scale(rabbit.lossyScale, new Vector3(.26f, .03f, .31f));
            rabbit.SetPositionAndRotation(hand.TransformPoint(palm) - rotation * foot, rotation);
        }
        if (visual == null) return;
        if (item.Light is HandLight.Flare or HandLight.Torch)
        {
            // Keep the fingers wrapped across the shaft even at steep camera angles.
            Vector3 fingers = forward - right * .22f + Vector3.up * .24f;
            var wrist = Quaternion.LookRotation(Vector3.Cross(Vector3.up, fingers), fingers);
            hand.rotation = Quaternion.Slerp(hand.rotation, wrist, weight);
        }
        visual.Align(hand.TransformPoint(palm), player.rotation * Quaternion.Euler(pitch, 0, 0));
    }
}
