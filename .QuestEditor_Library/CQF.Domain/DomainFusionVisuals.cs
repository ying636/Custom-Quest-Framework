#if RIMWORLD_1_7
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class DomainFusionVisuals : IDisposable
{
    public DomainFusionVisuals(DomainDef first, DomainDef second)
    {
        firstDefinition = first;
        secondDefinition = second;
        try
        {
            boundary = new Material(DefDatabase<ShaderDef>.GetNamed("CQF_DomainFusionBoundary").Shader) { renderQueue = 2901 };
            boundary.SetColor("_Color", first.contestColor);
            boundary.SetColor("_SecondaryColor", second.contestColor);
        }
        catch { Dispose(); throw; }
    }

    public void Draw(Vector3 firstCenter, float firstRadius, Vector3 secondCenter, float secondRadius,
        float time, float contactAge, float opacity, float firstFraction)
    {
        if (boundary == null) throw new ObjectDisposedException(nameof(DomainFusionVisuals));
        if (first == null && firstDefinition.surface != null) first = new DomainSurfaceVisuals(firstDefinition.surface);
        if (second == null && secondDefinition.surface != null) second = new DomainSurfaceVisuals(secondDefinition.surface);
        if (boundary.renderQueue != 2901) boundary.renderQueue = 2901;
        Vector4 a = new(firstCenter.x, firstCenter.z, firstRadius, 1f);
        Vector4 b = new(secondCenter.x, secondCenter.z, secondRadius, 2f);
        float bias = (0.5f - Mathf.Clamp01(firstFraction)) * Math.Min(firstRadius, secondRadius) * 3f;
        Vector4 clash = new(bias, contactAge, 0f, 1f);
        firstCenter.y = secondCenter.y = AltitudeLayer.LayingPawn.AltitudeFor() - 0.008f;
        first?.Draw(MeshPool.plane10, Matrix4x4.TRS(firstCenter, Quaternion.identity, new Vector3(firstRadius * 2f + 1f, 1f, firstRadius * 2f + 1f)),
            time, a, new Vector4(b.x, b.y, b.z, 1f), opacity, clash);
        second?.Draw(MeshPool.plane10, Matrix4x4.TRS(secondCenter, Quaternion.identity, new Vector3(secondRadius * 2f + 1f, 1f, secondRadius * 2f + 1f)),
            time + 6f, new Vector4(b.x, b.y, b.z, 1f), new Vector4(a.x, a.y, a.z, 2f), opacity, clash);
        float minX = Math.Min(a.x - a.z, b.x - b.z) - 1f;
        float minZ = Math.Min(a.y - a.z, b.y - b.z) - 1f;
        float width = Math.Max(a.x + a.z, b.x + b.z) + 1f - minX;
        float height = Math.Max(a.y + a.z, b.y + b.z) + 1f - minZ;
        properties.SetVector("_SurfaceCircle", a);
        properties.SetVector("_SurfaceRival", b);
        properties.SetVector("_SurfaceClash", clash);
        properties.SetVector("_SurfaceState", new Vector4(time + 6f, 0f, Mathf.Clamp01(opacity), 1f));
        GenDraw.DrawMeshNowOrLater(MeshPool.plane10,
            Matrix4x4.TRS(new Vector3(minX + width * 0.5f, firstCenter.y + 0.001f, minZ + height * 0.5f), Quaternion.identity, new Vector3(width, 1f, height)),
            boundary, false, properties);
    }

    public void Dispose()
    {
        first?.Dispose();
        second?.Dispose();
        if (boundary != null) UnityEngine.Object.Destroy(boundary);
        first = second = null;
        boundary = null;
    }

    internal void DrawThreeWay(Vector3 firstCircle, Vector3 secondCircle, Vector3 thirdCircle, Color thirdColor, float time, float opacity)
    {
        if (boundary == null) throw new ObjectDisposedException(nameof(DomainFusionVisuals));
        float left = Mathf.Min(firstCircle.x - firstCircle.z, Mathf.Min(secondCircle.x - secondCircle.z, thirdCircle.x - thirdCircle.z)) - 0.5f;
        float right = Mathf.Max(firstCircle.x + firstCircle.z, Mathf.Max(secondCircle.x + secondCircle.z, thirdCircle.x + thirdCircle.z)) + 0.5f;
        float bottom = Mathf.Min(firstCircle.y - firstCircle.z, Mathf.Min(secondCircle.y - secondCircle.z, thirdCircle.y - thirdCircle.z)) - 0.5f;
        float top = Mathf.Max(firstCircle.y + firstCircle.z, Mathf.Max(secondCircle.y + secondCircle.z, thirdCircle.y + thirdCircle.z)) + 0.5f;
        Vector3 center = new((left + right) * 0.5f, AltitudeLayer.LayingPawn.AltitudeFor() - 0.013f, (bottom + top) * 0.5f);
        properties.SetVector("_SurfaceCircle", new Vector4(firstCircle.x, firstCircle.y, firstCircle.z, 0f));
        properties.SetVector("_SurfaceRival", new Vector4(secondCircle.x, secondCircle.y, secondCircle.z, 0f));
        properties.SetVector("_SurfaceClash", new Vector4(thirdCircle.x, thirdCircle.y, thirdCircle.z, 2f));
        properties.SetVector("_SurfaceReveal", new Vector4(thirdColor.r, thirdColor.g, thirdColor.b, 0f));
        properties.SetVector("_SurfaceState", new Vector4(time, 0f, opacity, 1f));
        if (boundary.renderQueue != 2898) boundary.renderQueue = 2898;
        GenDraw.DrawMeshNowOrLater(MeshPool.plane10,
            Matrix4x4.TRS(center, Quaternion.identity, new Vector3(right - left, 1f, top - bottom)), boundary, false, properties);
    }

    private readonly MaterialPropertyBlock properties = new();
    private readonly DomainDef firstDefinition;
    private readonly DomainDef secondDefinition;
    private DomainSurfaceVisuals? first;
    private DomainSurfaceVisuals? second;
    private Material? boundary;
}
#endif
