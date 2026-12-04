#if RIMWORLD_1_7
using UnityEngine;
using Verse;

namespace QuestEditor_Library;

internal sealed class DomainContestPanorama : IDisposable
{
    public void Draw(MapComponent_Domain battlefield, DomainContest contest)
    {
        DomainTerritoryPartition partition = contest.Partition;
        if (partition != previous || revision != partition.Revision) Refresh(battlefield, contest, partition);
        material ??= new Material(DefDatabase<ShaderDef>.GetNamed("CQF_DomainContestPanorama").Shader);
        DomainPanoramaDraw draw = context!;
        draw.UpdateView();
        properties.SetVector("_SurfaceView", draw.State);
        draw.DrawPlane(material, properties);
        for (int index = 0; index < battlefield.InstanceCount; index++)
        {
            MapComponent_Domain side = battlefield.InstanceAt(index);
            if (!side.Active || !touchesEdge[index]) continue;
            draw.Owner = index;
            side.Worker?.DrawContestPanorama(draw);
        }
    }

    public void Dispose()
    {
        if (field != null) UnityEngine.Object.Destroy(field);
        if (material != null) UnityEngine.Object.Destroy(material);
        field = null;
        context = null;
        material = null;
        previous = null;
    }

    private void Refresh(MapComponent_Domain battlefield, DomainContest contest, DomainTerritoryPartition partition)
    {
        int width = partition.Width, height = partition.Height;
        int length = 2 * (width + height);
        if (field == null || field.width != length)
        {
            if (field != null) UnityEngine.Object.Destroy(field);
            field = new Texture2D(length, 3, TextureFormat.RGBA32, false, true)
                { name = "CQF_ContestPanorama", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
            owners = new int[length];
            pixels = new Color32[length * 3];
        }
        if (partition != previous) context = new DomainPanoramaDraw(battlefield.map, field);
        Array.Clear(touchesEdge, 0, touchesEdge.Length);
        for (int x = 0; x < width; x++)
        {
            owners[x] = contest.OwnerAt(battlefield, new IntVec3(x, 0, 0))?.InstanceIndex ?? -1;
            owners[width + height + x] = contest.OwnerAt(battlefield, new IntVec3(width - 1 - x, 0, height - 1))?.InstanceIndex ?? -1;
        }
        for (int z = 0; z < height; z++)
        {
            owners[width + z] = contest.OwnerAt(battlefield, new IntVec3(width - 1, 0, z))?.InstanceIndex ?? -1;
            owners[width * 2 + height + z] = contest.OwnerAt(battlefield, new IntVec3(0, 0, height - 1 - z))?.InstanceIndex ?? -1;
        }
        for (int index = 0; index < battlefield.InstanceCount; index++)
        {
            Color source = battlefield.InstanceAt(index).Definition.contestColor;
            colors[index] = source.a > 0f ? source : new Color(0.43f, 0.42f, 0.40f);
        }
        Span<int> weights = stackalloc int[MapComponent_Domain.MaximumDomains];
        const int blend = 8;
        const float normalizer = 1f / ((blend + 1) * (blend + 1));
        for (int index = 0; index < length; index++)
        {
            weights.Clear();
            for (int offset = -blend; offset <= blend; offset++)
            {
                int owner = owners[(index + offset + length) % length];
                if (owner < 0) continue;
                touchesEdge[owner] = true;
                weights[owner] += blend + 1 - Math.Abs(offset);
            }
            Color tint = Color.clear;
            for (int side = 0; side < battlefield.InstanceCount; side++)
                tint += colors[side] * (weights[side] * normalizer);
            pixels[index] = tint;
            pixels[index + length] = new Color(weights[0] * normalizer, weights[1] * normalizer,
                weights[2] * normalizer, weights[3] * normalizer);
            pixels[index + length * 2] = new Color(weights[4] * normalizer, weights[5] * normalizer,
                weights[6] * normalizer, weights[7] * normalizer);
        }
        field.SetPixels32(pixels);
        field.Apply(false);
        previous = partition;
        revision = partition.Revision;
    }

    private readonly MaterialPropertyBlock properties = new();
    private readonly bool[] touchesEdge = new bool[MapComponent_Domain.MaximumDomains];
    private readonly Color[] colors = new Color[MapComponent_Domain.MaximumDomains];
    private int[] owners = Array.Empty<int>();
    private Color32[] pixels = Array.Empty<Color32>();
    private DomainTerritoryPartition? previous;
    private Material? material;
    private Texture2D? field;
    private DomainPanoramaDraw? context;
    private int revision = -1;
}
#endif
