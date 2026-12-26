using UnityEngine;
using UnityEngine.Rendering;

namespace FrostBound;

// The reflector shares its material with the casing. Blend a small unlit
// surface over just the glass, leaving the original facets visible at the rim.
internal sealed class FlashlightLens
{
    static Mesh low = null!, high = null!;
    static Material glass = null!;
    readonly MeshFilter filter;
    readonly MeshRenderer renderer;

    internal FlashlightLens(Transform model)
    {
        if (!glass) glass = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
        var face = new GameObject("Flashlight lens") { layer = model.gameObject.layer };
        face.transform.SetParent(model, false);
        // The glass slopes back slightly. Leave 1 mm clearance to avoid flicker.
        face.transform.localPosition = new Vector3(0, .0516f, .150f);
        face.transform.localRotation = Quaternion.Euler(-4.45f, 0, 0);
        filter = face.AddComponent<MeshFilter>();
        renderer = face.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = glass;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    internal void Set(HeldGear item)
    {
        renderer.enabled = item.Lit;
        if (!item.Lit) return;
        // Unity can unload an unused mesh during a region change. Resolve it
        // when the beam is switched on, while the filter can retain it.
        ref var mesh = ref (item.HighBeam ? ref high : ref low);
        if (!mesh) mesh = Disc(item.HighBeam);
        filter.sharedMesh = mesh;
    }

    static Mesh Disc(bool bright)
    {
        const int sides = 32;
        var vertices = new List<Vector3> { Vector3.zero };
        var colors = new List<Color> { Color.white };
        var triangles = new List<int>();
        Ring(bright ? .022f : .010f, Color.white);
        Ring(.037f, new Color(.91f, .96f, 1, bright ? .96f : .72f));
        Ring(.050f, new Color(.82f, .92f, 1, bright ? .82f : .46f));
        Ring(.052f, Color.clear);
        var mesh = new Mesh { vertices = vertices.ToArray(), colors = colors.ToArray(), triangles = triangles.ToArray() };
        mesh.RecalculateBounds();
        return mesh;

        void Ring(float radius, Color color)
        {
            int start = vertices.Count;
            for (int i = 0; i < sides; i++)
            {
                float angle = 2 * Mathf.PI * i / sides;
                vertices.Add(new Vector3(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle), 0));
                colors.Add(color);
                int a = start + i, b = start + (i + 1) % sides;
                if (start == 1) triangles.AddRange(new[] { 0, a, b });
                else triangles.AddRange(new[] { a - sides, a, b, a - sides, b, b - sides });
            }
        }
    }
}
