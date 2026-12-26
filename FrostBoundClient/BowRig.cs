using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace FrostBound;

// The pickup is a single mesh, including the string. Only bend a private
// instance on the remote player. The projectile still belongs to WeaponsManager.
internal sealed class BowRig
{
    readonly ArmRig left, right;
    readonly BowMotion motion = new();
    readonly Transform model, chest, head;
    readonly Mesh? mesh;
    readonly Il2CppStructArray<Vector3>? vertices;
    readonly Vector3[] original = Array.Empty<Vector3>(), delta = Array.Empty<Vector3>();
    Transform? arrow;
    bool hardened;
    float lastDraw;
    const float StringTravel = .43f;
    const float TipTravel = .14f;
    static readonly Vector3 grip = new(.175f, .03f, 0);
    static readonly Vector3 palm = new(0, .09f, -.043f);

    internal BowRig(Animator animator, Transform model)
    {
        this.model = model;
        left = new ArmRig(animator, true);
        right = new ArmRig(animator, false);
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        var child = model.Find("BowMesh");
        if (!child) return;
        var filter = child.GetComponent<MeshFilter>();
        if (!filter) return;
        var source = filter.sharedMesh;
        if (!source || !source.isReadable || source.name != "bow_complete" || source.vertexCount != 1700) return;
        mesh = filter.mesh;
        mesh.MarkDynamic();
        vertices = mesh.vertices;
        original = new Vector3[vertices.Length];
        delta = new Vector3[vertices.Length];
        for (int i = 0; i < original.Length; i++)
        {
            var v = original[i] = vertices[i];
            // Pull both tips back and inward. The string forms two straight
            // segments between their serving wraps and the nock at y=.058.
            float limb = Mathf.Clamp01(Mathf.Abs(v.y - grip.y) / .60f);
            float bend = limb * limb;
            float back = TipTravel * bend;
            if (Mathf.Abs(v.x + .0566f) < .002f && v.y > -.55f && v.y < .61f)
            {
                float t = Mathf.Abs(v.y - .058f) / (v.y < .058f ? .628f : .563f);
                back = Mathf.Lerp(StringTravel, TipTravel, t);
            }
            delta[i] = new Vector3(-back, -.145f * (v.y - .058f) * bend, 0);
        }
    }

    internal void Dispose()
    {
        if (mesh) UnityEngine.Object.Destroy(mesh);
    }

    void Bend(float draw)
    {
        if (mesh == null || vertices == null || draw == lastDraw) return;
        lastDraw = draw;
        for (int i = 0; i < original.Length; i++) vertices[i] = original[i] + delta[i] * draw;
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }

    void ShowArrow(HeldGear item, Vector3 nock)
    {
        if (motion.Nock <= 0)
        {
            if (arrow != null && arrow.gameObject.activeSelf) arrow.gameObject.SetActive(false);
            return;
        }
        if (arrow == null || hardened != item.Hardened)
        {
            // Copy only the render components. No second ArrowItem, physics,
            // inventory entry or damage trigger while the arrow is nocked.
            var prefab = AssetManager.GetAssetFromGame<GameObject>(item.Hardened ? "GEAR_ArrowHardened" : "GEAR_Arrow");
            if (!prefab) return;
            var part = prefab.transform.Find("ArrowMesh");
            if (!part) return;
            if (arrow == null)
            {
                arrow = new GameObject("Nocked arrow").transform;
                arrow.SetParent(model, false);
                arrow.gameObject.layer = model.gameObject.layer;
                arrow.gameObject.AddComponent<MeshFilter>();
                arrow.gameObject.AddComponent<MeshRenderer>();
            }
            arrow.GetComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
            arrow.GetComponent<MeshRenderer>().sharedMaterials = part.GetComponent<MeshRenderer>().sharedMaterials;
            hardened = item.Hardened;
        }
        if (!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);
        float load = 1 - motion.Nock;
        arrow.localPosition = nock + new Vector3(-.045f * load, -.115f * load, .012f + .04f * load);
        arrow.localRotation = Quaternion.Euler(0, 90, 12 * load);
    }

    internal void Release() => motion.Release();

    internal void Reset()
    {
        motion.Reset();
        Bend(0);
        if (arrow != null && arrow.gameObject.activeSelf) arrow.gameObject.SetActive(false);
    }

    internal void Apply(Transform player, HeldGear item, float pitch)
    {
        if (!left.Valid || !right.Valid) return;
        motion.Advance(item.Bow, Time.deltaTime);
        var draw = Mathf.SmoothStep(0, 1, motion.Draw);
        float raise = Mathf.SmoothStep(0, 1, motion.Raise);
        var frame = player.rotation * Quaternion.Euler(pitch, 0, 0);
        var side = player.right;
        var up = frame * Vector3.up;
        var forward = frame * Vector3.forward;
        float ready = Mathf.SmoothStep(0, 1, motion.Ready);
        // Carry an empty bow diagonally beside the left hip. The stock clip
        // holds both hands up at the string even when there is no arrow.
        var carry = player.rotation * Quaternion.Euler(0, -25, -52);
        var load = player.rotation * Quaternion.Euler(12, -19, -18);
        var aim = Quaternion.LookRotation(-side, up);
        var rest = Quaternion.Slerp(carry, load, ready) * Quaternion.Euler(0, -90, 0);
        var rotation = Quaternion.Slerp(rest, aim, raise);
        // Turn the shoulders side-on while keeping the head on target.
        // This gives the drawing elbow room to travel behind the jaw.
        if (chest && head && raise > 0)
        {
            var look = head.rotation;
            chest.rotation = Quaternion.AngleAxis(55f * raise, player.up) * chest.rotation;
            head.rotation = look;
        }
        var shoulders = (left.Upper.position + right.Upper.position) * .5f;
        var low = shoulders + player.rotation * Vector3.Lerp(
            new(-.22f, -.50f, .36f), new(-.10f, -.27f, .51f), ready);
        // Extend from the shoulder, retaining a slight bend at full draw.
        var extended = shoulders + side * .065f + up * .105f + forward * .793f;
        var support = rotation * Quaternion.Euler(0, 27 * (1 - ready), -90);
        var gripTarget = Vector3.Lerp(low, extended, raise);
        var supportPole = Vector3.Lerp(-side * .35f - player.up, -side - up * .4f, raise);
        left.Reach(gripTarget - support * palm, support, supportPole, 1);
        var contact = left.Hand.TransformPoint(palm);
        Bend(draw);
        var nock = new Vector3(-.0566f - StringTravel * draw, .058f, 0);
        ShowArrow(item, nock);
        var pull = Quaternion.LookRotation(side + forward * .65f, forward - side * .65f);
        var origin = contact - rotation * grip;
        // The drawing hand follows the arrow up, then slips back past the
        // cheek on release instead of chasing the string towards the grip.
        var pinch = origin + rotation * nock + side * .02f;
        pinch -= forward * Mathf.Max(0, (StringTravel + .08f) * motion.FollowThrough - StringTravel * draw);
        var free = shoulders + player.rotation * new Vector3(.245f, -.59f, .085f);
        var wrist = Vector3.Lerp(free, pinch - pull * palm, ready);
        var relaxed = Quaternion.LookRotation(side, player.forward * .25f - player.up);
        var pole = Vector3.Lerp(side * .45f - player.forward - player.up, side * .55f + up * .13f - forward, raise);
        right.Reach(wrist, Quaternion.Slerp(relaxed, pull, ready), pole, 1);
        // All held props are parented to the right wrist. Pin the grip to
        // the left hand after both wrists have finished moving.
        model.SetPositionAndRotation(origin, rotation);
    }
}
