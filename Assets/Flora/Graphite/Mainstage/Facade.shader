Shader "Flora/Iris | Facade"
{
 Properties
 {
    [HideInInspector] _OrbitSignal("Cage rotation glint tide",Vector)=(0,0,0,0)
    [HideInInspector] _StageSignal("Phrase hit air phase",Vector)=(0,0,0,0)
    [HideInInspector] _StageTrim("Fixtures crown shafts brightness",Vector)=(1,1,1,1)
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
    Cull Off ZWrite On
    Pass
    {
      Tags {"LightMode"="SRPDefaultUnlit"}
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #pragma multi_compile_instancing
      #pragma multi_compile_fog
      #include "../Iris.hlsl"
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      #include "../Noir/Noir.hlsl"
      float4 _FloraFinish;
      TEXTURE2D(_FloraSteelRough); SAMPLER(sampler_FloraSteelRough);
      TEXTURE2D(_FloraSteelNormal); SAMPLER(sampler_FloraSteelNormal);
      TEXTURE2D(_FloraSlateAlbedo); SAMPLER(sampler_FloraSlateAlbedo);
      TEXTURE2D(_FloraSlateRough); SAMPLER(sampler_FloraSlateRough);
      CBUFFER_START(UnityPerMaterial)
       float4 _StageSignal, _StageTrim, _OrbitSignal;
      CBUFFER_END
      struct V {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 data:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
      struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 data:TEXCOORD3;float fog:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO};
      F vert(V v)
      {
         F o;UNITY_SETUP_INSTANCE_ID(v);ZERO_INITIALIZE(F,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
         float3 p=v.p.xyz,n=v.n;
         if(v.data.x>7.5)
         {
             float3 at=TransformObjectToWorld(float3(0,0,0));
             float offset=at.x*.52+at.z*.19;
             float d=v.data.w;
             float theta=_OrbitSignal.y*(at.x>0?1:-1);
             float stretch=d*(.19*_OrbitSignal.x+.082*_OrbitSignal.w);
             float phi=sin(theta+offset)*.17+.26*_OrbitSignal.w;
             p.xy*=1+stretch;
             p.z+=sin(PI*v.uv.y)*d*_OrbitSignal.x*.06;
             float si,co; sincos(theta,si,co);
             p.xy=float2(co*p.x-si*p.y,si*p.x+co*p.y);
             n.xy=float2(co*n.x-si*n.y,si*n.x+co*n.y);
             sincos(phi,si,co);
             p.yz=float2(co*p.y-si*p.z,si*p.y+co*p.z);
             n.yz=float2(co*n.y-si*n.z,si*n.y+co*n.z);
         }
         else
         {
             float open=v.data.w*v.uv.y*_StageSignal.x;
             p.y+=.48*open;
             p.x+=.25*open*sign(p.x);
         }
         o.pos=TransformObjectToHClip(p);
         o.world=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);
         o.uv=v.uv;o.data=v.data;o.fog=ComputeFogFactor(o.pos.z);return o;
      }
      float glow(float d){return exp2(-d*d);}
      float4 frag(F i):SV_Target
      {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 view=GetWorldSpaceNormalizeViewDir(i.world),n=SafeNormalize(i.n);
        float type=i.data.x, row=i.data.y, gain=i.data.z;
        float u=i.uv.x,t=i.uv.y;
        float2 grainUV=float2(i.world.y*.84,(abs(i.world.x)+i.world.z*.13)*1.7);
        float2 stoneUV=float2(i.world.x*.42,(i.world.z+i.world.y)*.36);
        float tooth=.4, slates=.02,rough=.46;
        if(_FloraFinish.x>.5)
        {
           tooth=SAMPLE_TEXTURE2D(_FloraSteelRough,sampler_FloraSteelRough,grainUV).r;
           float2 scratch=UnpackNormal(SAMPLE_TEXTURE2D(_FloraSteelNormal,sampler_FloraSteelNormal,grainUV)).xy;
           n=SafeNormalize(n+float3(scratch.y,scratch.x,0)*.31);
           slates=SAMPLE_TEXTURE2D(_FloraSlateAlbedo,sampler_FloraSlateAlbedo,stoneUV).g;
           rough=SAMPLE_TEXTURE2D(_FloraSlateRough,sampler_FloraSlateRough,stoneUV).r;
        }
        float facing=saturate(abs(dot(n,view)));
        float rim=pow(1-facing,3.5);
        float3 ray=reflect(-view,n);
        float soft=glow((dot(ray,float3(.13,.92,-.37))-.22)/.28);
        float key=glow((ray.y-.53)/(.017+.074*tooth));
        float edgeRef=glow((ray.y+.17)/(.045+.085*tooth));
        float rise=_StageSignal.x, bass=_StageSignal.y, air=_StageSignal.z;
        float top=smoothstep(.36,.92,rise);
        float lead=_FloraTransit.w*1.72-.68*row;
        float travel=glow((lead-.54)/.19)*max(_FloraTransit.y,_FloraTransit.z);
        float wave=pow(saturate(.5+.5*cos(_StageSignal.w*3-6*row)),5)*rise;
        float power=.08+.25*rise+.24*top+.21*wave+.29*travel;
        float3 steel=float3(.46,.58,.61);
        float3 silver=float3(.91,.95,.94);
        float3 ink=float3(.30,.48,.54);
        float3 aqua=lerp(IrisIce,IrisPearl,.39);
        float3 accent=lerp(aqua,float3(1,.89,.74),.48*top*row);
        float3 lining=lerp(float3(.22,.44,.49),accent,.26+.32*gain);
        float3 glaze=ink*(.011+.025*soft)+steel*(.107*key+.039*edgeRef+.077*rim);
        glaze*=1.18-.45*tooth;
        float3 rgb;
        if(type>7.5)
        {
           // A dark oxidised finish broken by brushed silver arrises. The spectral
           // highlights are local reflections, not luminous outlines or overlays.
           float3 axis=normalize(float3(-.57,.73,-.34));
           float topKey=glow((dot(ray,axis)-.63)/(.086+.12*tooth));
           float skirt=glow((ray.y+.42)/.28);
           float beacon=pow(saturate(.5+.5*cos(2*PI*row-_OrbitSignal.y*2)),6);
           float lip=glow((u-.075)/(.024+fwidth(u)));
           float streak=glow((t-.32-.23*sin(row*2*PI+_OrbitSignal.y))/.16);
           rgb=glaze*.81+ink*(.018+.076*skirt);
           rgb+=silver*gain*(.045+.19*topKey+.075*rim+.16*lip);
           rgb+=IrisPearl*streak*(.06+.35*_OrbitSignal.z)*(.26+beacon)*gain;
        }
        else if(type<.5)
        {
           // Slate fascia, broken shadow gap below the tread and a cool lit arris.
           float cap=abs(n.y),ao=.55+.45*smoothstep(0,.42,t);
           float shelf=glow((t-.78)/.087)*(1-cap);
           float vein=clamp(.72+slates*15-.43*rough,.58,1.38);
           rgb=ink*(.012+.018*cap+.015*soft)*vein*ao;
           rgb+=.014*power*shelf*accent*_StageTrim.x;
           rgb+=silver*.023*glow((t-.987)/.019)*(1-cap);
        }
        else if(type<1.5)
        {
           // Smoked slits in folded titanium; retain dark mass even during the drop.
           float w=abs(2*u-1);
           float etch=pow(.5+.5*cos(41*w+2*sin(t*4.4)),8)*(1-smoothstep(.024,.11,fwidth(w)));
           float seam=glow((w-.48)/(.13+fwidth(w)));
           float edge=smoothstep(.963-fwidth(w),1,w);
           float taper=smoothstep(.01,.5,t);
           float moire=glow((t-.19-.69*_FloraTransit.w)/.16)*_FloraTransit.y;
           rgb=glaze*(.8+.22*etch);
           rgb+=seam*taper*lining*(.013+.083*power+.045*moire)*_StageTrim.y;
           rgb+=edge*(.027+.084*power)*silver;
           rgb+=.011*etch*taper*ink;
        }
        else if(type<2.5)
        {
           rgb=glaze*(1.15+.45*gain)+(.013+.041*soft+.086*key)*silver*gain;
        }
        else if(type<3.5)
        {
           float chase=glow((t*1.1-lead)/.18)*max(_FloraTransit.y,_FloraTransit.z);
           float tail=glow((t-.22-.51*wave)/.21);
           float foot=1-smoothstep(1.51,1.61,i.world.y);
           float envelope=lerp(.031+.13*power+.19*chase+.061*air,
               .06+.17*power+.25*chase+.32*tail*power,foot);
           rgb=lining*envelope*_StageTrim.x;
        }
        else if(type<5.5)
        {
           // Convex central optic: a dark lens, one controlled crescent and a pupil.
           float arc=glow((ray.y-.35)/.076)*smoothstep(.12,.47,ray.x);
           float pupil=glow(t/.35);
           float reticle=glow((t-.61)/(.012+.4*fwidth(t)));
           rgb=.43*glaze+ink*(.021+.03*soft);
           rgb+=accent*(.14*arc+.18*reticle+.045*rim);
           rgb+=aqua*pupil*(.1+.76*power+.32*bass)*_StageTrim.y;
        }
        else if(type<6.5)
        {
           float tick=smoothstep(.85,.98,cos(u*PI*64))*(1-smoothstep(.004,.02,fwidth(u)));
           rgb=glaze*(.32+.44*gain)+silver*.04*tick*smoothstep(.48,.89,t);
        }
        else
        {
           // Twelve overlaid leaves inside the machined aperture.
           float polished=glow((u-.07)/(.035+fwidth(u)));
           float mark=glow((t-.42)/(.011+fwidth(t)));
           float inner=pow(1-t,2);
           rgb=glaze*(.48+.55*u)+ink*.023;
           rgb+=silver*(.04+.055*soft)*polished;
           rgb+=lining*(.019*mark+.032*inner+.082*wave*inner)*_StageTrim.y;
        }
        
        if(_NoirFill.w>.5)
        {
            if(type>.5 && type<7.5)
            {
                float material=type<1.5?.39:type<2.5?.63:type<3.5?.14:type<5.5?.75:.3;
                float3 specular=NoirFilm(ray,rim,.16+.56*tooth,material*_NoirGlass.y);
                rgb+=specular*(.67+.28*gain+.22*_NoirBand.y);
            }
            rgb=NoirAir(rgb,i.world);
        }

        float mono=dot(rgb,float3(.21,.72,.07));
        rgb=lerp(mono.xxx,rgb,_FloraIris.x)*_StageTrim.w;
        return float4(MixFog(min(rgb,2.15),i.fog),1);
      }
      ENDHLSL
    }
 }
 Fallback Off
}
