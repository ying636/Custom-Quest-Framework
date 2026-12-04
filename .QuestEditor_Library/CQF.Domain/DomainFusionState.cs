using UnityEngine;

namespace QuestEditor_Library;

public readonly struct DomainFusionState
{
    public DomainFusionState(Vector3 center, float radius, Vector3 rival, float rivalRadius, bool second, float time, float blend, float bias)
    {
        circle = new Vector4(center.x, center.z, radius, second ? 2f : 1f);
        other = new Vector4(rival.x, rival.z, rivalRadius, 0f);
        state = new Vector4(time, blend, bias, 1f);
    }

    internal DomainFusionState(Vector3 own, Vector3 rival, Vector3 third, float time, float blend)
    {
        circle = new Vector4(own.x, own.y, own.z, blend);
        other = new Vector4(rival.x, rival.y, rival.z, time);
        state = new Vector4(third.x, third.y, third.z, 2f);
    }

    public void Apply(MaterialPropertyBlock properties)
    {
        properties.SetVector("_FusionCircle", circle);
        properties.SetVector("_FusionRival", other);
        properties.SetVector("_FusionState", state);
    }

    private readonly Vector4 circle;
    private readonly Vector4 other;
    private readonly Vector4 state;
}
