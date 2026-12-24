using UnityEngine;

namespace FrostBoundClient;

internal static class SurvivorHair
{
    private static Mesh shape;

    internal static GameObject Create(Animator animator, GameObject hair)
    {
        // TLD_Person_Model_Last maps the actual Head bone to the LeftEye slot.
        var head = animator.GetBoneTransform(HumanBodyBones.LeftEye);
        var source = hair.GetComponent<Renderer>();
        if (!head || !source) return null;
        if (!shape) shape = Build();
        var obj = new GameObject("SurvivorHair") { layer = hair.layer };
        obj.transform.SetParent(head, false);
        obj.AddComponent<MeshFilter>().sharedMesh = shape;
        obj.AddComponent<MeshRenderer>().sharedMaterial = source.sharedMaterial;
        return obj;
    }

    private static Mesh Build()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        const int sides = 10;
        // Cross sections run from the crown down to the tips in head-local metres.
        void Lock(params (float x, float y, float z, float width, float depth)[] rings)
        {
            int start = vertices.Count;
            foreach (var ring in rings)
            {
                int row = vertices.Count;
                for (int i = 0; i < sides; i++)
                {
                    float angle = 2 * Mathf.PI * i / sides;
                    vertices.Add(new Vector3(ring.x + ring.width * Mathf.Cos(angle),
                        ring.y, ring.z + ring.depth * Mathf.Sin(angle)));
                    if (row == start) continue;
                    int a = row + i, b = row + (i + 1) % sides;
                    triangles.AddRange(new[] { a - sides, b - sides, a, a, b - sides, b });
                }
            }
        }
        Lock((0,.188f,-.04f,0,0), (0,.15f,-.066f,.072f,.053f),
             (0,.108f,-.098f,.049f,.046f), (0,.085f,-.125f,.024f,.023f),
             (0,.04f,-.149f,.043f,.032f), (.009f,-.048f,-.16f,.038f,.027f),
             (.021f,-.121f,-.175f,.019f,.014f), (.032f,-.159f,-.17f,0,0));
        foreach (int side in new[] { -1, 1 })
            Lock((side*.055f,.174f,.018f,0,0), (side*.085f,.12f,.035f,.018f,.034f),
                 (side*.089f,.05f,.049f,.012f,.022f), (side*.078f,-.018f,.066f,0,0));
        var mesh = new Mesh { name = "Tied hair", vertices = vertices.ToArray(),
            triangles = triangles.ToArray(), uv = Enumerable.Repeat(new Vector2(.5f,.5f), vertices.Count).ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
