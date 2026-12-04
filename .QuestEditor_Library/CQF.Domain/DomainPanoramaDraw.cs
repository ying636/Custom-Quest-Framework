#if RIMWORLD_1_7
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

public sealed class DomainPanoramaDraw
{
    internal DomainPanoramaDraw(Map map, Texture2D field)
    {
        this.field = field;
        size = new Vector2(map.Size.x, map.Size.z);
    }

    internal int Owner { private get; set; }
    public Vector4 State => new(size.x, size.y, Owner, time);

    internal void UpdateView()
    {
        Camera camera = Find.Camera;
        Vector3 center = camera.transform.position;
        center.y = AltitudeLayer.BelowTerrain.AltitudeFor() + 0.01f;
        float height = camera.orthographicSize * 2f + 4f;
        viewport = Matrix4x4.TRS(center, Quaternion.identity, new Vector3(height * camera.aspect + 4f, 1f, height));
        time = GenTicks.TicksGame / 60f;
    }

    public void Configure(MaterialPropertyBlock properties)
    {
        properties.SetTexture("_CQF_PanoramaField", field);
        properties.SetVector("_CQF_PanoramaState", State);
    }

    public void DrawPlane(Material material, MaterialPropertyBlock properties)
    {
        Configure(properties);
        Graphics.DrawMesh(MeshPool.plane10, viewport, material, 0, null, 0, properties);
    }

    private readonly Texture2D field;
    private readonly Vector2 size;
    private Matrix4x4 viewport;
    private float time;
}
#endif
