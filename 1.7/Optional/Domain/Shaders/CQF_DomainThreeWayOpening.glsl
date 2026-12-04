#ifndef CQF_DOMAIN_THREE_WAY_OPENING
#define CQF_DOMAIN_THREE_WAY_OPENING
vec2 cqfOpeningWarp(vec2 point,float time)
{
    return point+vec2(sin(point.y*0.66-time*1.1),sin(point.x*0.71+time*0.9))*0.28;
}

float cqfOpeningCoverage(vec2 point,vec3 circle)
{
    return smoothstep(0.05,0.4,circle.z)*(1.0-smoothstep(-0.32,0.16,length(point-circle.xy)-circle.z));
}

float cqfOpeningPressure(vec2 point,vec2 warped,vec3 own,vec3 rival)
{
    float margin=distance(warped,own.xy)-distance(warped,rival.xy);
    return cqfOpeningCoverage(point,rival)*smoothstep(0.0,0.27,margin);
}

float cqfThreeWayOpeningMask(vec2 point,vec3 own,vec3 rival,vec3 third,float time,float blend)
{
    vec2 warped=cqfOpeningWarp(point,time);
    return 1.0-max(cqfOpeningPressure(point,warped,own,rival),cqfOpeningPressure(point,warped,own,third))*blend;
}
#endif
