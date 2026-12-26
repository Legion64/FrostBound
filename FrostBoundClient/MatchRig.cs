using UnityEngine;

namespace FrostBound;

// Two-bone IK is applied after the walk/crouch clip, so both hands share the
// moving shoulder frame. HoldMatch supplies the right-hand pinch.
internal sealed class MatchRig
{
    readonly ArmRig left, right;
    readonly Transform index, thumb;
    readonly Transform[] fingers;
    readonly MatchMotion motion = new();

    internal MatchRig(Animator animator)
    {
        left = new ArmRig(animator, true);
        right = new ArmRig(animator, false);
        index = animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
        thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);
        fingers = new Transform[12];
        for (int i = 0; i < fingers.Length; i++)
            fingers[i] = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal + i);
    }

    internal bool Apply(Transform player, HeldGear item, HeldLightVisual? visual, bool available, float pitch)
    {
        motion.Advance(item, available, Time.deltaTime);
        if (motion.Weight <= 0 || !left.Valid || !right.Valid) return false;

        float weight = Mathf.SmoothStep(0, 1, motion.Weight);
        float shield = motion.Shield, strike = motion.Strike;
        Vector3 center = (left.Upper.position + right.Upper.position) * .5f;
        var frame = player.rotation;
        Vector3 up = Vector3.up, side = player.right;
        float breathe = .005f * Mathf.Sin(Time.time * 3f);
        Vector3 point = center + frame * new Vector3(.078f - .071f * shield,
            -.22f + .125f * shield + breathe - pitch * .0012f, .402f + .026f * shield);
        var matchRotation = frame * Quaternion.Euler(12, 0, 9 + 43 * strike);

        // In SkyCoopPlayer hand space +Y points down the fingers, -Z into the palm.
        Quaternion Palm(Vector3 direction, Vector3 thumbSide) =>
            frame * Quaternion.LookRotation(Vector3.Cross(thumbSide, direction), direction);
        var rightPalm = Palm(new Vector3(-.73f, .25f, .68f), Vector3.up);
        var leftPalm = Palm(new Vector3(.48f, .16f + .34f * shield, .81f), Vector3.down);
        Vector3 box = center + frame * new Vector3(-.082f, -.185f + breathe - pitch * .0012f, .421f);
        float thickness = item.Name == "GEAR_WoodMatches" ? .020f : .0134f;
        Vector3 contact = box + leftPalm * Vector3.back * thickness;
        point = Vector3.Lerp(point, contact - matchRotation * Vector3.up * MatchVisual.Length, strike);
        Vector3 pinch = new(.045f, .143f, -.052f);
        if (index && thumb)
        {
            Vector3 tips = (index.position + index.up * .021f + thumb.position + thumb.up * .02f) * .5f;
            pinch = right.Hand.InverseTransformPoint(tips);
        }
        right.Reach(point - rightPalm * pinch, rightPalm, side * .7f - up, weight);
        point = right.Hand.TransformPoint(pinch);

        Vector3 tip = point + matchRotation * Vector3.up * MatchVisual.Length;
        Vector3 palmCenter = Vector3.Lerp(box, tip + frame * new Vector3(-.062f, .006f, .048f), shield);
        left.Reach(palmCenter - leftPalm * new Vector3(0, .093f, -.032f), leftPalm, -side * .7f - up, weight);
        for (int i = 0; i < fingers.Length; i++)
        {
            var finger = fingers[i];
            if (!finger) continue;
            float curl = i % 3 == 0 ? 34f : i % 3 == 1 ? 26f : 15f;
            finger.localRotation = Quaternion.Slerp(finger.localRotation,
                Quaternion.Euler(-curl - (1 - shield) * 12, 0, 0), weight);
        }
        visual?.PlaceMatch(point, matchRotation, left.Hand, motion);
        return true;
    }

}
