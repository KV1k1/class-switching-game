using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public sealed class WeaponPreview : IDisposable
{
    const float PreviewSpacing = 16f;
    readonly GameObject stage;
    readonly Camera camera;
    readonly Light key;
    readonly Dictionary<ClassData, RenderTexture> images = new Dictionary<ClassData, RenderTexture>();

    public WeaponPreview()
    {
        stage = new GameObject("Forge Weapon Preview");
        stage.transform.position = new Vector3(0f, -600f, 0f);
        var cameraObject = new GameObject("Forge Preview Camera");
        cameraObject.transform.SetParent(stage.transform, false);
        camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.10f, 0.073f, 0.065f);
        camera.orthographic = true;
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 7f;
        camera.GetUniversalAdditionalCameraData().renderShadows = false;
        key = new GameObject("Forge Preview Light").AddComponent<Light>();
        key.transform.SetParent(stage.transform, false);
        key.type = LightType.Point;
        key.color = new Color(1f, 0.91f, 0.79f);
        key.range = 5f;
        key.intensity = 5f;
    }

    public RenderTexture GetImage(ClassData weaponClass)
    {
        if (images.TryGetValue(weaponClass, out RenderTexture cached) && cached.IsCreated()) return cached;

        GameObject model = WeaponAppearance.Create(weaponClass, stage.transform, true);
        if (model == null) return null;

        // Keep shots outside one another's frustums even during same-frame renders.
        // The small light range also keeps the preview stations from lighting each other.
        Vector3 station = Vector3.down * (images.Count * PreviewSpacing);
        model.transform.localRotation = Quaternion.identity;
        model.transform.localPosition = station;

        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0)
        {
            ParkModel(model);
            return null;
        }
        foreach (MeshRenderer renderer in renderers)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        Bounds bounds = GetBounds(renderers);
        if (bounds.size.y > bounds.size.z * 1.6f)
        {
            model.transform.localRotation = Quaternion.Euler(0f, 0f, -23f);
            bounds = GetBounds(renderers);
        }
        Vector3 direction = bounds.size.z > bounds.size.x * 1.4f
            ? new Vector3(1f, 0.23f, -0.36f)
            : new Vector3(0.25f, 0.13f, -1f);
        camera.transform.position = bounds.center + direction.normalized * 3f;
        camera.transform.LookAt(bounds.center);
        key.transform.position = bounds.center + direction.normalized * 1.4f + Vector3.up * 1.1f;
        camera.orthographicSize = Mathf.Max(bounds.size.y, Mathf.Max(bounds.size.x, bounds.size.z) * 0.8f) * 0.66f;

        var image = cached != null ? cached : new RenderTexture(560, 396, 24) { name = weaponClass.className + " Forge Preview" };
        var request = new RenderPipeline.StandardRequest { destination = image };
        image.Create();
        if (!RenderPipeline.SupportsRenderRequest(camera, request))
        {
            ParkModel(model);
            images.Remove(weaponClass);
            Release(image);
            return null;
        }

        RenderPipeline.SubmitRenderRequest(camera, request);
        ParkModel(model);
        images[weaponClass] = image;
        return image;
    }

    static void ParkModel(GameObject model)
    {
        // Unity destroys the model at the end of the frame. Move it out of the
        // preview area now so another tab can render in the same frame.
        model.transform.position += Vector3.down * 100f;
        model.SetActive(false);
        Object.Destroy(model);
    }

    static Bounds GetBounds(MeshRenderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (MeshRenderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    public void Dispose()
    {
        if (stage != null)
        {
            stage.SetActive(false);
            Object.Destroy(stage);
        }
        foreach (RenderTexture image in images.Values) Release(image);
        images.Clear();
    }

    static void Release(RenderTexture image)
    {
        if (image == null) return;
        image.Release();
        Object.Destroy(image);
    }
}
