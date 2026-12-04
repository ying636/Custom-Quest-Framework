#version 450
layout(location = 2) in vec2 vWorld;
layout(location = 0) out vec4 outColor;
layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _Color;
    vec4 _SecondaryColor;
    vec4 _Flow;
    vec4 _SurfaceState;
    vec4 _SurfaceCircle;
    vec4 _SurfaceRival;
    vec4 _SurfaceView;
    vec4 _SurfaceReveal;
    vec4 _SurfaceClash;
    float _EffectTime;
} uMaterial;
layout(set = 2, binding = 1) uniform sampler2D _CQF_PanoramaField;
#include "CQF_DomainPanoramaField.glsl"

float fogHash(vec2 cell)
{
    vec3 p = fract(vec3(cell.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}

float fogNoise(vec2 point)
{
    vec2 cell = floor(point);
    vec2 f = smoothstep(0.0, 1.0, fract(point));
    return mix(mix(fogHash(cell), fogHash(cell + vec2(1.0, 0.0)), f.x),
        mix(fogHash(cell + vec2(0.0, 1.0)), fogHash(cell + vec2(1.0, 1.0)), f.x), f.y);
}

void main()
{
    vec4 state = uMaterial._SurfaceView;
    float distance = cqfPanoramaDistance(vWorld, state.xy);
    if (distance < -1.0) discard;
    vec3 tint = texture(_CQF_PanoramaField, vec2(cqfPanoramaCoordinate(vWorld, state.xy), 0.8333333)).rgb;
    float fog = fogNoise(vWorld * vec2(0.032, 0.071) + state.w * vec2(0.018, 0.007));
    float shade = fogNoise(vWorld * 0.096 - state.w * vec2(0.016, 0.014));
    float wash = 1.0 - smoothstep(3.0, 76.0, distance + (fog - 0.5) * 12.0);
    vec3 color = vec3(0.030, 0.029, 0.041) + vec3(0.029, 0.026, 0.035) * (fog * 0.74 + shade * 0.26);
    color += tint * wash * (0.13 + 0.13 * fog);
    outColor = vec4(color, smoothstep(-1.0, 0.0, distance));
}
