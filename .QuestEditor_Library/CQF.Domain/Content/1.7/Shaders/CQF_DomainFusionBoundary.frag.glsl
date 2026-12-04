#version 450
#include "CQF_DomainContact.glsl"
#include "CQF_DomainThreeWayOpening.glsl"
layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;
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

vec4 threeWayGround(vec2 point,float time)
{
    vec3 a=uMaterial._SurfaceCircle.xyz;
    vec3 b=uMaterial._SurfaceRival.xyz;
    vec3 c=uMaterial._SurfaceClash.xyz;
    vec3 coverage=vec3(cqfOpeningCoverage(point,a),cqfOpeningCoverage(point,b),cqfOpeningCoverage(point,c));
    vec3 weight=coverage*vec3(cqfThreeWayOpeningMask(point,a,b,c,time,1.0),
        cqfThreeWayOpeningMask(point,b,a,c,time,1.0),cqfThreeWayOpeningMask(point,c,a,b,time,1.0));
    vec3 tint=(weight.x*uMaterial._Color.rgb+weight.y*uMaterial._SecondaryColor.rgb+weight.z*uMaterial._SurfaceReveal.rgb)
        /max(dot(weight,vec3(1.0)),0.001);
    float grain=0.5+0.5*sin(point.x*1.6+sin(point.y*1.2)+time*0.7)*sin(point.y*2.2-point.x*0.9-time*0.55);
    return vec4(vec3(0.014,0.017,0.019)+tint*(0.08+grain*0.014),
        max(coverage.x,max(coverage.y,coverage.z))*uMaterial._SurfaceState.z);
}

void main()
{
    vec2 point = vWorld;
    float t = uMaterial._SurfaceState.x;
    if (uMaterial._SurfaceClash.w > 1.5)
    {
        outColor=threeWayGround(point,t);
        return;
    }
    float firstEdge = length(point-uMaterial._SurfaceCircle.xy)-uMaterial._SurfaceCircle.z;
    float secondEdge = length(point-uMaterial._SurfaceRival.xy)-uMaterial._SurfaceRival.z;
    float wave = sin(dot(point,vec2(0.75,1.13))-t*2.4+sin(point.y*0.65+t)*1.2)*0.55
        +sin(point.y*2.7+point.x*0.35+t*3.2)*0.18;
    float front = domainContactFront(point,uMaterial._SurfaceCircle.xyz,uMaterial._SurfaceRival.xyz)+wave+uMaterial._SurfaceClash.x;
    float overlap = 1.0-smoothstep(-0.3,0.15,max(firstEdge,secondEdge));
    float seam = exp(-front*front*7.0)*overlap;
    float sparks = pow(max(0.0,sin(point.x*5.3+point.y*7.4-t*12.0)),8.0);
    float rimDistance = min(firstEdge,secondEdge);
    float firstRim = exp(-firstEdge*firstEdge*24.0)*uMaterial._Color.a;
    float secondRim = exp(-secondEdge*secondEdge*24.0)*uMaterial._SecondaryColor.a;
    float rim = max(firstRim,secondRim);
    vec2 axis = uMaterial._SurfaceRival.xy-uMaterial._SurfaceCircle.xy;
    float axisLength = max(0.001,length(axis));
    vec2 direction = length(axis) > 0.001 ? axis/axisLength : vec2(1.0,0.0);
    float along = (axisLength*axisLength+uMaterial._SurfaceCircle.z*uMaterial._SurfaceCircle.z
        -uMaterial._SurfaceRival.z*uMaterial._SurfaceRival.z)/(2.0*axisLength);
    vec2 contact = uMaterial._SurfaceCircle.xy+direction*along;
    if (abs(uMaterial._SurfaceCircle.z-uMaterial._SurfaceRival.z) >= axisLength)
    {
        vec3 inner = uMaterial._SurfaceCircle.z < uMaterial._SurfaceRival.z ? uMaterial._SurfaceCircle.xyz : uMaterial._SurfaceRival.xyz;
        contact = inner.xy+direction*inner.z*0.8;
    }
    float age = uMaterial._SurfaceClash.y;
    float pulseDistance = length(point-contact)-age*9.0;
    float pulse = exp(-pulseDistance*pulseDistance*5.0)*(1.0-smoothstep(0.3,1.6,age));
    pulse *= (1.0-smoothstep(-0.1,0.2,rimDistance))*min(uMaterial._Color.a,uMaterial._SecondaryColor.a);
    vec3 color = mix(uMaterial._Color.rgb,uMaterial._SecondaryColor.rgb,smoothstep(-0.4,0.4,front));
    color = mix(color,vec3(1.0,0.87,0.84),seam*(0.35+sparks*0.45));
    float alpha = clamp(seam*(0.35+sparks*0.6)+rim*0.65+pulse*0.6,0.0,1.0)*uMaterial._SurfaceState.z;
    outColor = vec4(color,alpha);
}
