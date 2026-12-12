#if RIMWORLD_1_7
using UnityEngine;

namespace QuestEditor_Library;

internal sealed class CQFProjectionSurface
{
    public CQFProjectionSurface(RenderTexture texture)
    {
        Texture = texture;
        Material = new Material(Verse.ShaderDatabase.Transparent)
        {
            mainTexture = texture,
            mainTextureScale = Vector2.one,
            mainTextureOffset = Vector2.zero
        };
    }

    public RenderTexture Texture { get; }
    public Material Material { get; }
    public bool Shared => users > 1;
    public int Frame { get; set; } = -1;

    public void Retain() => users++;

    public void Release()
    {
        if (--users == 0) CQFProjectionRenderRetirement.Retire(Texture, Material);
    }

    private int users = 1;
}
#endif
