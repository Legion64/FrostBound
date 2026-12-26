using Il2Cpp;
using UnityEngine;
using static FrostBound.VisualChecks.Profile;
using Object = UnityEngine.Object;

namespace FrostBound.VisualChecks;

internal sealed class Capture : IDisposable
{
    Camera field;

    internal void Take(Comps.NetworkPlayer actor, Pose pose)
    {
        var lights = actor.gameObject.GetComponentsInChildren<Light>(true)
            .Where(l => l.name == "Held light" && l.enabled && l.gameObject.activeInHierarchy).ToArray();
        var grip = actor.m_GearHandPose.ToString();
        if (grip != pose.Grip || lights.Length != (pose.Variant == 0 ? 0 : 1))
            throw new InvalidOperationException($"{pose.Label}: unexpected grip {grip} or active light count {lights.Length}");
        if (pose.Gear == "GEAR_Torch" && pose.Variant == 0 &&
            actor.gameObject.GetComponentsInChildren<Renderer>(false).Any(r => r.enabled &&
                r.name == "RadialGradient" && r.transform.parent && r.transform.parent.name == "GEAR_Torch"))
            throw new InvalidOperationException($"{pose.Label}: unlit torch still has a visible halo");
        if (pose.Gear == "GEAR_Flashlight" && pose.Variant > 0)
        {
            var beam = lights.Single();
            if (beam.type != LightType.Spot || (beam.range > 24) != (pose.Variant == 2))
                throw new InvalidOperationException($"{pose.Label}: unexpected beam type or range {beam.range}");
        }
        if (!field)
        {
            field = new GameObject("Visual check camera").AddComponent<Camera>();
            field.enabled = false;
            field.clearFlags = CameraClearFlags.SolidColor;
            field.backgroundColor = new Color(.1f, .15f, .2f);
            field.nearClipPlane = .05f;
            field.farClipPlane = 130f;
            field.aspect = 960f / 640;
            field.fieldOfView = 34;
            field.allowHDR = false;
        }
        var tr = actor.transform;
        var center = tr.position + tr.up * 1.25f + tr.forward * .08f;
        field.transform.position = center + tr.right * 1.7f + tr.up * .32f + tr.forward * 2.6f;
        field.transform.LookAt(center);
        Render(field, 640, pose.Label);
        if (pose.PlayerView) Render(GameManager.GetMainCamera(), 540, "player-" + pose.Label);
        Log($"SHOT {pose.Label} remote={actor.m_PlayerID} grip={grip} lights={lights.Length}");
    }

    internal static void LiveScreenshot()
    {
        string request = Path.Combine(Root, "screenshot");
        if (!File.Exists(request)) return;
        try
        {
            File.Delete(request);
            Render(GameManager.GetMainCamera(), 1080, "camera", 1920);
            Log("SHOT live player camera");
        }
        catch (Exception e)
        {
            Log("Camera capture failed " + e);
            Signal("camera-failed");
        }
    }

    // Batch mode has no screen backbuffer to save. Render the real cameras
    // to a temporary GPU target, restoring the game's camera even on failure.
    static void Render(Camera camera, int height, string label, int width = 960)
    {
        if (!camera) throw new InvalidOperationException("Missing camera for " + label);
        var previous = camera.targetTexture;
        var active = RenderTexture.active;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        Texture2D image = null;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply(false);
            string path = Path.Combine(Root, label + ".png");
            File.WriteAllBytes(path + ".tmp", ImageConversion.EncodeToPNG(image));
            File.Move(path + ".tmp", path, true);
        }
        finally
        {
            camera.targetTexture = previous;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(target);
            if (image) Object.Destroy(image);
        }
    }

    public void Dispose()
    {
        if (field) Object.Destroy(field.gameObject);
        field = null;
    }
}
