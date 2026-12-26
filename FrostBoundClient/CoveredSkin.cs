using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace FrostBound;

// The body shares one skin material from the chest to the fingertips.
// Only redirect the body's weights. Clothing, held gear and colliders
// continue to follow the original skeleton at full size.
internal sealed class CoveredSkin
{
    [System.Flags]
    internal enum Region { None = 0, Torso = 1, Arms = 2, Hands = 4 }

    internal static Region Top(string name) => name switch
    {
        "GEAR_DownVest" or "GEAR_InsulatedVest" or "GEAR_TeeShirt" or
        "GEAR_TShirtGBI" or "GEAR_TShirtCM" or "GEAR_TShirtSnappy" => Region.Torso,
        _ => Region.Torso | Region.Arms
    };

    readonly SkinnedMeshRenderer body;
    readonly Il2CppReferenceArray<Transform> original;
    readonly List<(int index, Region region, Transform inset)> bindings = new();
    Region covered;

    internal CoveredSkin(SkinnedMeshRenderer body)
    {
        this.body = body;
        original = body.bones;
        for (int i = 0; i < original.Length; i++)
        {
            var bone = original[i];
            if (!bone) continue;
            // Local Y follows the limb. Preserve joint spacing under sleeves.
            switch (bone.name)
            {
                case "Spine2": case "Chest": case "chest_l": case "chest_r":
                    bindings.Add((i, Region.Torso, Inset(bone, new(.8f, 1, .8f))));
                    break;
                case "arms_l_01": case "arms_l_02": case "arms_r_01": case "arms_r_02":
                    bindings.Add((i, Region.Arms, Inset(bone, new(.5f, 1, .5f))));
                    break;
                case "hand_l": case "hand_r":
                    // Keep even curled fingertips inside the palm of a mitten.
                    var palm = Inset(bone, Vector3.one * .05f);
                    palm.localPosition = new(0, .05f, -.015f);
                    for (int j = 0; j < original.Length; j++)
                        if (original[j] && original[j].IsChildOf(bone))
                            bindings.Add((j, Region.Hands, palm));
                    break;
            }
        }
    }

    static Transform Inset(Transform bone, Vector3 scale)
    {
        var inset = new GameObject("Covered skin").transform;
        inset.SetParent(bone, false);
        inset.localScale = scale;
        return inset;
    }

    // These hats have stray weights on the upper arms. Capture their rest
    // transforms before animation starts so raising a bow cannot pull the cap
    // through the scalp. The brim and crown should move with the head alone.
    internal static void FitHat(SkinnedMeshRenderer hat, Transform head)
    {
        if (!hat || !head) return;
        var bones = hat.bones;
        for (int i = 0; i < bones.Length; i++)
        {
            var bone = bones[i];
            if (!bone || bone.name is not ("Neck" or "arms_l_01" or "arms_r_01")) continue;
            var anchor = new GameObject("Hat anchor").transform;
            anchor.SetParent(head, false);
            anchor.SetPositionAndRotation(bone.position, bone.rotation);
            bones[i] = anchor;
        }
        hat.bones = bones;
    }

    internal void Apply(Region next)
    {
        if (next == covered || !body) return;
        var bones = body.bones;
        foreach (var (index, region, inset) in bindings)
            bones[index] = (next & region) != 0 ? inset : original[index];
        body.bones = bones;
        covered = next;
    }
}
