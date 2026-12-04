float cqfPanoramaDistance(vec2 point, vec2 size)
{
    vec2 edge = min(point, size - point);
    return length(max(-edge, vec2(0.0))) - max(min(edge.x, edge.y), 0.0);
}

float cqfPanoramaCoordinate(vec2 point, vec2 size)
{
    vec2 q = clamp(point, vec2(0.5), size - 0.5);
    vec2 edge = min(point, size - point);
    float entry;
    if (edge.y < edge.x)
        entry = point.y < size.y * 0.5 ? q.x : size.x * 2.0 + size.y - q.x;
    else
        entry = point.x > size.x * 0.5 ? size.x + q.y : (size.x + size.y) * 2.0 - q.y;
    return entry / ((size.x + size.y) * 2.0);
}

vec2 cqfPanoramaBankPoint(vec2 point, vec2 size)
{
    vec2 outside = clamp(point, vec2(0.0), size);
    if (any(notEqual(outside, point))) return outside;
    vec2 edge = min(point, size - point);
    if (edge.x < edge.y) return vec2(point.x < size.x * 0.5 ? 0.0 : size.x, point.y);
    return vec2(point.x, point.y < size.y * 0.5 ? 0.0 : size.y);
}

float cqfPanoramaClaim(sampler2D field, vec4 state, vec2 point)
{
    int owner = int(state.z + 0.5);
    vec4 layer = texture(field, vec2(cqfPanoramaCoordinate(point, state.xy), owner < 4 ? 0.5 : 0.1666667));
    return layer[owner % 4];
}

float cqfPanoramaWeight(sampler2D field, vec4 state, vec2 point, float fadeStart, float fadeEnd)
{
    float distance = cqfPanoramaDistance(point, state.xy);
    if (distance <= -0.85 || distance >= fadeEnd) return 0.0;
    return cqfPanoramaClaim(field, state, point)
        * smoothstep(-0.85, 1.2, distance) * (1.0 - smoothstep(fadeStart, fadeEnd, distance));
}
