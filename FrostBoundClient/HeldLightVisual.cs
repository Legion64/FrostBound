using Il2Cpp;
using Il2CppTLD.Gear;
using UnityEngine;

namespace FrostBound;

// A remote prop never owns fuel, batteries, burn timers or first-person lights.
internal sealed class HeldLightVisual
{
    readonly Transform model;
    readonly HandLight kind;
    readonly GameObject? fx, highFx;
    readonly Light light;
    readonly Quaternion lensOffset = Quaternion.identity;
    readonly MatchVisual? match;
    readonly FlashlightLens? lens;
    internal LanternVisual? Lantern { get; }
    readonly Renderer? cap;
    readonly Transform? torchGlow;
    readonly ParticleSystem[] particles = Array.Empty<ParticleSystem>();
    readonly Vector3 handle;
    bool igniteOnAlignment;

    internal HeldLightVisual(GameObject obj, HeldGear item)
    {
        model = obj.transform;
        kind = item.Light;
        GameObject? Child(GameObject? part) =>
            part != null && part != obj && part.transform.IsChildOf(model) ? part : null;

        // Read the prefab's anchors while the visual copy is being stripped.
        switch (kind)
        {
            case HandLight.Torch:
                // The halo is a sibling of the flame FX, not a child of it.
                torchGlow = model.Find("RadialGradient");
                var torch = obj.GetComponent<TorchItem>();
                if (torch) { torch.enabled = false; fx = Child(torch.m_FXGameObject); }
                var torchIntensity = obj.GetComponent<TorchIntensity>();
                if (torchIntensity) torchIntensity.enabled = false;
                handle = new Vector3(-.18f, .043f, -.01f);
                break;
            case HandLight.Flare:
                var flare = obj.GetComponent<FlareItem>();
                if (flare) { flare.enabled = false; fx = Child(flare.m_FXGameObject); }
                var intensity = obj.GetComponent<FlareIntensity>();
                if (intensity) intensity.enabled = false;
                var cover = model.Find("UncappedFlareMesh/FlareCapMesh");
                if (cover)
                {
                    cap = cover.GetComponent<Renderer>();
                    cover.gameObject.SetActive(true);
                }
                handle = new Vector3(-.074f, .0204f, 0);
                break;
            case HandLight.Lantern:
                Lantern = new LanternVisual(model);
                var lamp = obj.GetComponent<KeroseneLampItem>();
                if (lamp) fx = Child(lamp.m_FXGameObject);
                if (fx != null)
                {
                    particles = fx.GetComponentsInChildren<ParticleSystem>(true).ToArray();
                    foreach (var ps in particles)
                    {
                        var main = ps.main;
                        main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        var rate = ps.GetComponent<ParticleRandomEmission>();
                        if (rate) rate.enabled = false;
                        var emission = ps.emission;
                        emission.rateOverTimeMultiplier = 110f;
                    }
                }
                break;
            case HandLight.Flashlight:
                lens = new FlashlightLens(model);
                var beam = obj.GetComponent<FlashlightItem>();
                if (beam)
                {
                    fx = Child(beam.m_FxObjectLow);
                    highFx = Child(beam.m_FxObjectHigh);
                    if (beam.m_LightIndoor)
                        lensOffset = Quaternion.Inverse(beam.m_LightIndoor.transform.rotation) * model.rotation;
                }
                break;
            case HandLight.Match:
                match = new MatchVisual(model);
                break;
        }
        foreach (var source in obj.GetComponentsInChildren<Light>(true))
        {
            source.enabled = false;
            // Lamp FX can turn the prefab's 20 m and 25 m lights back on.
            if (Lantern != null && source.gameObject != obj && source.gameObject != fx)
                source.gameObject.SetActive(false);
            // Switching FX groups can re-enable the prefab's short-range light
            // and wash out the entire metal rim on high beam.
            if (lens != null && source.name == "LightGlass" && source.gameObject != obj)
                source.gameObject.SetActive(false);
        }
        foreach (var collider in obj.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var body in obj.GetComponentsInChildren<Rigidbody>(true))
        {
            body.isKinematic = true;
            UnityEngine.Object.Destroy(body);
        }
        var emitter = new GameObject("Held light").transform;
        emitter.SetParent(model, false);
        if (kind is HandLight.Flare or HandLight.Torch)
        {
            // Both meshes run along local +X. The FX group pivot is near the
            // middle of the shaft, not the burning end of the uncapped mesh.
            emitter.localPosition = kind == HandLight.Flare
                ? new Vector3(.092f, .0204f, 0) : new Vector3(.218f, .04f, -.01f);
            particles = obj.GetComponentsInChildren<ParticleSystem>(true).ToArray();
            foreach (var ps in particles)
            {
                // The particle group is a container. Place the emitting children
                // independently so that moving the parent cannot offset them twice.
                if (ps.name == "FlareSparks") continue;
                if (ps.name is "Core" or "Smoke" or "Sparks")
                    ps.transform.position = emitter.position;
                // The animator resets the hand before the carry rig aligns it
                // each frame. World-space particles spawn at the lowered hand.
                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
        }
        else if (kind == HandLight.Lantern) emitter.localPosition = new Vector3(0, .167f, 0);
        else if (kind == HandLight.Match) emitter.localPosition = Vector3.up * MatchVisual.Length;
        light = emitter.gameObject.AddComponent<Light>();
        light.type = kind == HandLight.Flashlight ? LightType.Spot : LightType.Point;
        light.color = kind switch
        {
            HandLight.Flashlight => new Color(.88f, .94f, 1f),
            HandLight.Flare when item.Name == "GEAR_BlueFlare" => new Color(.2f, .5f, 1f),
            HandLight.Flare => new Color(1f, .12f, .04f),
            HandLight.Lantern => new Color(1f, .76f, .43f),
            _ => new Color(1f, .65f, .28f)
        };
        Set(HeldGear.Empty);
    }

    internal void Set(HeldGear item)
    {
        // The cap is also the parent of the fire. Hide only its mesh.
        if (cap != null) cap.enabled = !item.Lit;
        if (torchGlow != null) torchGlow.gameObject.SetActive(item.Lit);
        igniteOnAlignment = item.Lit && kind is HandLight.Flare or HandLight.Torch;
        if (!item.Lit)
            foreach (var ps in particles) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (fx != null && !igniteOnAlignment) fx.SetActive(item.Lit && (!item.HighBeam || highFx == null));
        if (Lantern != null && item.Lit)
            foreach (var ps in particles)
                if (!ps.isPlaying) ps.Play(false);
        if (highFx != null) highFx.SetActive(item.HighBeam);
        lens?.Set(item);
        light.enabled = item.Lit && match == null && !igniteOnAlignment;
        if (!item.Lit) return;
        (light.range, light.intensity) = kind switch
        {
            HandLight.Match => (2.5f, 1.2f),
            HandLight.Torch => (6f, 2f),
            HandLight.Lantern => (5f, 1f),
            HandLight.Flashlight => item.HighBeam ? (32f, 6f) : (16f, 2.5f),
            _ => (7f, 1.6f)
        };
        if (kind == HandLight.Flashlight) light.spotAngle = item.HighBeam ? 28f : 48f;
    }

    internal void PlaceMatch(Vector3 point, Quaternion rotation, Transform left, MatchMotion motion) =>
        match?.Place(point, rotation, left, motion, light);

    internal void Align(Vector3 grip, Quaternion aim)
    {
        if (kind == HandLight.Flashlight)
        {
            var rotation = aim * lensOffset;
            model.SetPositionAndRotation(grip - rotation * new Vector3(0, .033f, -.055f), rotation);
            light.transform.SetPositionAndRotation(model.TransformPoint(new Vector3(0, .052f, .15f)), aim);
        }
        else if (kind is HandLight.Flare or HandLight.Torch)
        {
            var forward = Vector3.ProjectOnPlane(aim * Vector3.forward, Vector3.up).normalized;
            var rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(14, 0, 90);
            model.SetPositionAndRotation(grip - rotation * handle, rotation);
            if (igniteOnAlignment)
            {
                igniteOnAlignment = false;
                if (fx != null) fx.SetActive(true);
                light.enabled = true;
                foreach (var ps in particles)
                    if (ps.gameObject.activeInHierarchy && !ps.isPlaying) ps.Play(false);
            }
        }
    }
}
