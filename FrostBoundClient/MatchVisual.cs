using UnityEngine;

namespace FrostBound;

// The inventory prefab contains only the box. Keep it in the other hand for
// the strike and render the stick independently at the pinch point.
internal sealed class MatchVisual
{
    internal const float Length = .054f;
    readonly Transform stick, box, flame;
    static Mesh shaft = null!, head = null!, fire = null!;
    static Material wood = null!, sulfur = null!, glow = null!;

    internal MatchVisual(Transform root)
    {
        stick = root;
        box = root.GetChild(0);
        if (!shaft) shaft = Shape((-.014f, 0), (-.014f, .002f), (Length, .002f), (Length, 0));
        if (!head) head = Shape((-.005f, .002f), (0, .004f), (.004f, .003f), (.005f, 0));
        if (!fire) fire = Shape((-.003f, 0), (.003f, .008f), (.012f, .009f), (.026f, .004f), (.039f, 0));
        if (!wood) wood = Finish(new Color(.9f, .68f, .42f));
        if (!sulfur) sulfur = Finish(new Color(.52f, .12f, .04f));
        if (!glow) glow = Finish(Color.black, new Color(2f, 1.12f, .35f));
        Part("Stick", shaft, wood, 0);
        Part("Head", head, sulfur, Length);
        flame = Part("Flame", fire, glow, Length);
        flame.gameObject.SetActive(false);

        Transform Part(string name, Mesh mesh, Material material, float height)
        {
            var part = new GameObject(name) { layer = root.gameObject.layer };
            part.transform.SetParent(root, false);
            part.transform.localPosition = Vector3.up * height;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }
    }

    internal void Place(Vector3 point, Quaternion rotation, Transform left, MatchMotion motion, Light light)
    {
        stick.SetPositionAndRotation(point, rotation);
        if (box.gameObject.activeSelf != motion.Box) box.gameObject.SetActive(motion.Box);
        if (motion.Box)
            box.SetPositionAndRotation(left.TransformPoint(new Vector3(0, .093f, -.032f)),
                left.rotation * Quaternion.Euler(-90, 0, 0));
        if (flame.gameObject.activeSelf != motion.Flame) flame.gameObject.SetActive(motion.Flame);
        light.enabled = motion.Flame;
        if (!motion.Flame) return;
        float dance = .1f * Mathf.Sin(Time.time * 21f) + .07f * Mathf.Sin(Time.time * 37f);
        flame.rotation = Quaternion.Euler(6 * dance, 0, 40 * dance);
        flame.localScale = new Vector3(1, 1 + dance, 1);
        light.intensity = .85f + dance;
    }

    static Material Finish(Color color, Color emission = default)
    {
        var material = new Material(Shader.Find("Legacy Shaders/VertexLit")) { color = color };
        material.SetColor("_Emission", emission);
        return material;
    }

    static Mesh Shape(params (float Height, float Radius)[] rings)
    {
        const int sides = 8;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        foreach (var (height, radius) in rings)
        {
            int start = vertices.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                vertices.Add(new Vector3(radius * Mathf.Cos(angle), height, radius * Mathf.Sin(angle)));
                if (start == 0) continue;
                int a = start + i, b = start + (i + 1) % sides;
                triangles.AddRange(new[] { a - sides, a, b - sides, a, b, b - sides });
            }
        }
        var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
