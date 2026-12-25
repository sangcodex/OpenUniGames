#include "../../Resources/Pulp.cginc"

float4 _WalkCut;
float _Beyond;
fixed4 section(Page p, fixed side : VFACE) : SV_Target
{
    if (_WalkCut.w > .5) return frag(p, side);
    float2 d = _WalkOrigin.xz - p.world.xz;
    float along = dot(d, _WalkCut.xy);
    float lateral = abs(d.x * _WalkCut.y - d.y * _WalkCut.x);
    float rise = max(.0, lateral - _WalkOrigin.w);
    float lip = _WalkOrigin.y + max(.0, along - 1.18) * _WalkCut.z;
    lip += max(.0, .123 - along) * 31 + rise * rise * 1.17;
    // Preserve the canopy and hanging sign when standing at the door.
    // A facade behind the lantern still folds away down to its foundation.
    if (_Beyond < -990)
    {
        float2 centre = float2(unity_ObjectToWorld._m03, unity_ObjectToWorld._m23);
        float front = saturate(dot(centre - _WalkOrigin.xz, _WalkCut.xy) - .34);
        lip += front * max(.0, .76 - along) * 16;
    }
    lip += 14 * max(0, _Beyond - _WalkOrigin.z);
    float paper = lip - p.world.y;
    clip(paper);
    fixed4 ink = frag(p, side);
    half rim = 1 - smoothstep(.01,.056,paper);
    ink.rgb = lerp(ink.rgb,half3(.94,.73,.47) * (1-.47*_Evening), rim*.74);
    return ink;
}
