#ifndef FLORA_SURFACE_INCLUDED
#define FLORA_SURFACE_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_FloraBus);
SAMPLER(sampler_FloraBus);
CBUFFER_START(UnityPerMaterial)
float _ZWrite;
float4 _BaseColor, _EdgeColor, _EmissionColor, _FloraState, _FloraLocalPlayerPos;
float4 _Route0, _Route1, _Route2, _Route3, _Limit0, _Limit1, _Limit2, _Limit3;
float _FloraSpeed, _FloraBrightness, _Phase, _Motion, _Wave, _Mode, _ZoneGain, _ZoneTransient;
float _Wire, _Thickness, _Emission, _Opacity, _Fresnel, _Displace, _Roughness, _Metallic;
float _Surface, _Metres, _Relief, _Wash, _Sheen;
float _LaminaDepth, _LaminaRefraction;
float _PaneScale, _PaneIOR, _PaneEdge;
CBUFFER_END
#include "AudioReactive.hlsl"
struct FloraIn
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    float2 botanical : TEXCOORD1;
    float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct FloraOut
{
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float4 data : TEXCOORD1; // edge, emission, alpha, wire
    float4 world : TEXCOORD2; // world xyz, shock pulse
    float4 nrm : TEXCOORD3; // world normal, high frequency
    float fogCoord : TEXCOORD4;
    UNITY_VERTEX_OUTPUT_STEREO
};
float ReadRoute(float4 route,float4 bounds)
{
    // route=(channel,destination,multiplier,offset), bounds=(low,high,enabled,reserved).
    if(bounds.z<.5) return 0;
    float index=clamp(round(route.x),0,11);
    if(_ZoneTransient<.5 && ((index>=7 && index<=9) || index==11)) return 0;
    float energy=SAMPLE_TEXTURE2D_LOD(_FloraBus,sampler_FloraBus,float2((index+.5)/12.0,.5),0).r;
    return clamp(energy*route.z+route.w,bounds.x,max(bounds.x,bounds.y));
}
float Signal(float4 routes, float dest)
{
    float4 ids=float4(_Route0.y,_Route1.y,_Route2.y,_Route3.y);
    float4 mask=1.0-step(.5,abs(ids-dest));
    return clamp(dot(routes,mask),-1.0,1.0);
}
float2 RotateFlora(float2 p, float a)
{
    float s,c; sincos(a,s,c); return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}
FloraOut FloraVert(FloraIn v)
{
    FloraOut o;
    UNITY_SETUP_INSTANCE_ID(v);
    ZERO_INITIALIZE(FloraOut,o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=v.vertex.xyz;
    float3 centre=TransformObjectToWorld(float3(0,0,0));
    float4 routes=float4(ReadRoute(_Route0,_Limit0),ReadRoute(_Route1,_Limit1),
                        ReadRoute(_Route2,_Limit2),ReadRoute(_Route3,_Limit3));
    routes*=min(_ZoneGain,1.0)*_FloraState.x;
    float motion=_Motion*_FloraState.y;
    float t=_Time.y*_FloraSpeed;
    float phase=6.283185*(_Phase+v.botanical.y)+dot(centre,float3(.091,.13,.057));
    float f=1.0+.48*Signal(routes,7);
    float a=Signal(routes,6);
    float pulse=Signal(routes,14)*_FloraState.z*_ZoneTransient;
    float growth=saturate(v.color.r);
    float rad=saturate(v.botanical.x);
    float3 n=normalize(v.normal+float3(0,.00001,0));
    float beat=sin(.61*t+phase+rad*2.1);
    float wave=sin(5.1*rad*f-1.15*t+phase);
    float glow=Signal(routes,9);
    float opacity=Signal(routes,10);
    float wire=Signal(routes,11);
    float motes=Signal(routes,12);
    if(_Mode<.5 || _Mode>3.5)
    {
        // Seeding uses observer proximity. Local head, not a mirror or reflection camera, wins.
        float unfold=1.0;
        if(_Mode>3.5)
        {
            float3 observer=lerp(GetCameraPositionWS(),_FloraLocalPlayerPos.xyz,saturate(_FloraLocalPlayerPos.w));
            unfold=1.0-smoothstep(1.5,8.0,distance(observer,centre));
            p*=lerp(.40,1.0,unfold);
            p.xz*=lerp(.43,1.0,unfold);
        }
        float shape=motion*growth;
        p*=1.0+motion*(.014*beat+.13*Signal(routes,0));
        p.xz*=1.0+shape*(.045*rad*_AudioBass*FloraResponse()+.19*Signal(routes,1)+.04*a*wave);
        p.y+=shape*(.14*Signal(routes,3)*rad*rad+.10*Signal(routes,4)+.035*wave*a);
        p.xz=RotateFlora(p.xz,shape*(.035*beat+.24*Signal(routes,2)+.08*sin(t*(.21+.12*Signal(routes,8))+phase)));
        p+=n*shape*(_Displace*(.22*wave+.65*Signal(routes,5)+.18*a*wave)+.045*pulse);
    }
    else if(_Mode<1.5)
    {
        float q=6.283185*v.uv.x;
        float spoke=sin(12*q+phase-v.botanical.y*6.283185+t*.73);
        p.xz*=1.0+motion*(.008*spoke+.14*Signal(routes,13)+.06*Signal(routes,0)+.12*pulse);
        p.y+=motion*_Wave*(.011+.035*a)*sin(8*q*f-t);
        p.xz=RotateFlora(p.xz,motion*(.015*t+.21*Signal(routes,2)));
        glow+=.32*pulse;
    }
    else if(_Mode<2.5)
    {
        // Keep the physical deck flat. The radial response is light only.
        pulse*=.60;
    }
    else
    {
        // Do not rotate or rescale particle billboards about the world origin.
        glow+=motes; opacity+=.4*motes;
    }
    o.pos=TransformObjectToHClip(p);
    o.uv=float4(v.uv,rad,v.color.g);
    o.data=float4(v.color.b,glow,saturate(_Opacity+opacity*.35)*(_Mode>2.5 && _Mode<3.5 ? v.color.a : 1.0),wire);
    o.world=float4(TransformObjectToWorld(p),pulse);
    o.nrm=float4(TransformObjectToWorldNormal(n),a);
    o.fogCoord=ComputeFogFactor(o.pos.z);
    return o;
}
float FloraLine(float x,float thickness)
{
    float d=abs(frac(x+.5)-.5);
    float aa=max(.0004,fwidth(x));
    return 1.0-smoothstep(thickness,thickness+aa,d);
}
float4 FloraFrag(FloraOut i):SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float t=_Time.y*_FloraSpeed;
    float3 rgb;
    float alpha=i.data.z;
    float luminance=max(0.0,_Emission*(1.0+.64*i.data.y));
    float wire=saturate(_Wire+i.data.w*.6);
    float detail=step(.5,_FloraState.w);
    if(_Mode>1.5 && _Mode<2.5)
    {
        float2 axis=i.uv.xy*float2(20.0,88.0)-float2(10.0,58.0);
        float r=length(axis);
        float ridge=FloraLine(r*.45-.07*t*_FloraState.y,.004);
        float circle=FloraLine(r*.129-.22*t*_FloraState.y,.008);
        float grid=max(FloraLine(axis.x*.5,.002),FloraLine(axis.y*.5,.002));
        float envelope=exp(-.036*r);
        float light=(.055+.09*detail*grid+_Wave*envelope*(ridge*.53+circle*(.22+1.1*i.world.w)+.16*i.nrm.w));
        rgb=_BaseColor.rgb+_EmissionColor.rgb*luminance*light;
        alpha=1.0;
    }
    else if(_Mode>2.5 && _Mode<3.5)
    {
        float radius=length(i.uv.xy*2-1);
        alpha*=1-smoothstep(.03,1,radius);
        rgb=_EmissionColor.rgb*(.22+luminance);
    }
    else if(_Mode>.5 && _Mode<1.5)
    {
        float accents=pow(saturate(.5+.5*cos(i.uv.x*75.3982-1.2*t*_FloraState.y)),5.0);
        rgb=_BaseColor.rgb+_EmissionColor.rgb*luminance*(.55+.45*accents);
    }
    else
    {
        float3 normal=normalize(i.nrm.xyz);
        float3 eye=GetWorldSpaceNormalizeViewDir(i.world.xyz);
        float fresnel=pow(1-saturate(abs(dot(eye,normal))),_Fresnel);
        float light=abs(dot(normal,normalize(float3(.38,.82,.47))));
        float3 halfDir=normalize(eye+normalize(float3(.38,.82,.47)));
        float shine=pow(saturate(abs(dot(normal,halfDir))),lerp(76,5,_Roughness));
        float veins=FloraLine(i.uv.x*6,.012*_Thickness)*.42;
        veins+=FloraLine(i.uv.y*9,.007*_Thickness)*.20*step(1.5,_FloraState.w);
        float seam=1-smoothstep(.0,max(.001,fwidth(i.uv.x)*1.4)+.013*_Thickness,min(i.uv.x,1-i.uv.x));
        float edge=saturate(max(seam,i.data.x*.7)+detail*veins);
        float pulse=.5+.5*sin(13*i.uv.z+6.283185*i.uv.w-t*.52*_FloraState.y);
        float3 sheen=lerp(_EdgeColor.rgb,_BaseColor.rgb,_Metallic);
        rgb=_BaseColor.rgb*(.4+.55*light)+sheen*shine*(.24+.22*_Metallic);
        rgb+=luminance*(_EmissionColor.rgb*(.09+.17*pulse+.44*fresnel+.32*i.world.w)+_EdgeColor.rgb*edge*wire);
        rgb+=FloraAccent(saturate(i.uv.z),edge);
        alpha*=saturate(.73+.27*fresnel+.16*edge);
        if(_FloraState.w<.5) alpha=lerp(alpha,1.0,.6);
    }
    float4 col=float4(clamp(rgb*_FloraBrightness,0,2.15),saturate(alpha));
    col.rgb=MixFog(col.rgb,i.fogCoord);
    return col;
}
#endif
