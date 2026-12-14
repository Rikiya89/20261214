#ifndef FLORA_NOIR
#define FLORA_NOIR
// Camera-local optical controls. All zero outside the gallery view.
float4 _NoirFill; // diffuse key, room return, optical strength, freshness
float4 _NoirBand; // breath, middle, silver, transient
float4 _NoirGlass; // pigment, surface gloss, emission, atmosphere
float4 _NoirMix; // palette, sample probe, floor contact, brightness
TEXTURECUBE(_NoirMap); SAMPLER(sampler_NoirMap);
float3 NoirTint(float3 c) {return lerp(dot(c,float3(.21,.72,.07)).xxx,c,_NoirMix.x);}
float3 NoirRef(float3 d,float rough)
{
   if(_NoirMix.y<.001) return 0;
   float3 light=SAMPLE_TEXTURECUBE_LOD(_NoirMap,sampler_NoirMap,d,clamp(rough*5.8,.8,5.2)).rgb;
   return NoirTint(min(light,1.12)*_NoirMix.y);
}
float3 NoirAir(float3 rgb,float3 pos)
{
    float3 delta=pos-GetCameraPositionWS();
    float depth=smoothstep(5.6,32,length(delta));
    // Let haze dissipate into open air above the rear wall.
    float altitude = 1 - smoothstep(10.25,22.67,pos.y);
    float veil = _NoirGlass.w * depth * (.53+.29*smoothstep(1,10,pos.y)) * altitude;
    return lerp(rgb,NoirTint(float3(.027,.046,.053)),veil);
}
float3 NoirFilm(float3 ray,float grazing,float rough,float weight)
{
   float slit=dot(ray,float3(.61,.75,-.25));
   float key=exp2(-pow(abs(slit-.61)/(.032+rough*.11),2));
   float pencil=exp2(-pow(abs(ray.y+.24)/(.019+rough*.056),2));
   float3 room=NoirRef(ray,rough);
   float3 ice=NoirTint(float3(.64,.86,.97));
   float3 warmth=NoirTint(float3(.98,.89,.76));
   float3 source=(key*ice*.15+pencil*warmth*.097)*_NoirFill.x;
   float3 tint=lerp(ice,warmth,.33+.22*sin(9*grazing+1.8*ray.y));
   return weight*((source*(.53+.6*_NoirBand.z)+room*tint*(.42+1.28*grazing))*(.21+.79*grazing));
}
#endif
