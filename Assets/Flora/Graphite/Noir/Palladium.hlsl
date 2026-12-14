#ifndef NOIR_PALLADIUM
#define NOIR_PALLADIUM
#include "Noir.hlsl"
// Backed by the actual gallery capture and the existing score.
// This function is evaluated only by the small, opaque metal parts.
void Palladium_float(float3 P,float3 N,float Metal,float Polish,float Highlight,
  out float3 ColorOut,out float MetallicOut,out float SmoothOut,out float3 EdgeOut)
{
    float3 v=normalize(_WorldSpaceCameraPos.xyz-P);
    float3 n=normalize(N+float3(0,.00001,0));
    float3 ray=reflect(-v,n);
    float rim=pow(1-saturate(abs(dot(v,n))),3);
    float band=dot(P,float3(43.82,58.3,21.37));
    float grain=sin(band)*sin(band*.61)*(1-smoothstep(.16,1.45,fwidth(band)));
    float optical=_NoirFill.x;
    float hall=.5+.5*sin(P.x*.78+P.y*.64+.38);
    float glossy=saturate(Polish+.047*grain+.04*hall+.037*_NoirBand.y);
    float silver=exp2(-pow(abs(ray.y-.29)/.14,2));
    float3 edge=NoirTint(float3(.73,.85,.89));
    ColorOut=edge*(.115+.12*hall+.04*grain);
    MetallicOut=Metal;
    SmoothOut=glossy;
    float brightness=optical>.001?_NoirMix.w:1;
    float warmth=Highlight*(.081+.16*hall+.28*silver+.076*rim);
    EdgeOut=brightness*(edge*warmth*(1+_NoirBand.z*.6+_NoirBand.w*.32)+NoirRef(ray,1-glossy)*(.17+.44*rim));
}
void Palladium_half(half3 P,half3 N,half Metal,half Polish,half Highlight,
 out half3 ColorOut,out half MetallicOut,out half SmoothOut,out half3 EdgeOut)
{
    float3 a,d;float b,c;Palladium_float(P,N,Metal,Polish,Highlight,a,b,c,d);
    ColorOut=a;MetallicOut=b;SmoothOut=c;EdgeOut=d;
}
#endif
