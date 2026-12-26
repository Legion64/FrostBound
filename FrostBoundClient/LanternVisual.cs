using UnityEngine;

namespace FrostBound;

// The pickup has its wire bail folded against the tank. The hand and the
// lantern move independently about the raised wire at the top of the arch.
internal sealed class LanternVisual
{
    static Mesh raised = null!;
    static int sourceId;
    readonly Transform model;
    readonly float gripHeight;

    internal LanternVisual(Transform model)
    {
        this.model = model;
        var body = model.Find("KeroseneLampB");
        var filter = body ? body.GetComponent<MeshFilter>() : null;
        gripHeight = filter != null && RaiseHandle(filter) ? .396f : .302f;
    }

    static bool RaiseHandle(MeshFilter filter)
    {
        var source = filter.sharedMesh;
        if (!source || !source.isReadable || source.name != "KeroseneLampBStaticMesh") return false;
        if (raised && source.GetInstanceID() == sourceId)
        {
            filter.sharedMesh = raised;
            return true;
        }

        // Only the wire lies in this narrow plane below the two hinge pins.
        // Guard the layout before changing a mesh on the remote prop.
        var pivot = new Vector3(0, .2161f, 0);
        var rotation = Quaternion.FromToRotation(new Vector3(-.337f, -1, 0), Vector3.up);
        var vertices = source.vertices;
        var normals = source.normals;
        if (normals.Length != vertices.Length) return false;
        int count = 0;
        for (int i = 0; i < vertices.Length; i++)
        {
            var offset = vertices[i] - pivot;
            if (offset.y >= -.001f || Mathf.Abs(offset.x - .337f * offset.y) >= .002f) continue;
            vertices[i] = pivot + rotation * offset;
            normals[i] = rotation * normals[i];
            count++;
        }
        if (count != 104) return false;
        sourceId = source.GetInstanceID();
        raised = filter.mesh;
        raised.vertices = vertices;
        raised.normals = normals;
        raised.RecalculateBounds();
        return true;
    }

    internal void Place(Transform hand, Transform player, float speed, float phase)
    {
        // Carry palm down. The wire runs across the curled fingers. Swing
        // about that line with the stride while keeping gravity independent of aim.
        hand.rotation = Quaternion.LookRotation(Vector3.up, player.forward);
        Vector3 grip = hand.TransformPoint(new Vector3(0, .10f, -.037f));
        float swing = 8f * Mathf.Clamp01(speed / 3f) * Mathf.Sin(2 * Mathf.PI * phase);
        model.rotation = player.rotation * Quaternion.Euler(swing, 0, 0) * Quaternion.Euler(0, -90, 0);
        model.position = grip - model.TransformVector(Vector3.up * gripHeight);
    }
}
