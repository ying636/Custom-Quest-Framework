#ifndef CQF_DOMAIN_TERRITORY_SAMPLING
#define CQF_DOMAIN_TERRITORY_SAMPLING

vec2 cqfTerritoryUv(vec2 point, vec2 size)
{
    return vec2(point.x, size.y - point.y) / size;
}

ivec2 cqfTerritoryTexel(ivec2 cell, ivec2 size)
{
    return ivec2(cell.x, size.y - 1 - cell.y);
}

#endif
