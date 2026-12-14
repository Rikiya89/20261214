Shader "Flora/Seed reliquary"
{
 Properties
 {
    [HideInInspector] _Score("Proximity energy lift phase",Vector)=(0,0,.1,0)
    [HideInInspector] _Power("Glow",Float)=1
    [HideInInspector] _Relay("Neighbour response",Float)=0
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
      CBUFFER_START(UnityPerMaterial)
       float4 _Score;
       float _Power, _Relay;
      CBUFFER_END
      struct V {float4 vertex:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 data:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID};
      struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float4 uv:TEXCOORD2;float fog:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
      F vert(V v)
      {
         F o;UNITY_SETUP_INSTANCE_ID(v);ZERO_INITIALIZE(F,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
         float3 p=v.vertex.xyz;
         float3 n=v.n;
         if(v.data.x>1.5)
         {
            float angle=_Score.w*.41;
            float s,c;sincos(angle,s,c);
            float2x2 rot=float2x2(c,s,-s,c);
            if(v.data.x<2.5)
            {
                p.xz*=1+_Score.z*v.uv.y*1.13;
                p.y-=.18*_Score.z*v.uv.y*v.uv.y;
            }
            p.xz=mul(rot,p.xz);n.xz=mul(rot,n.xz);
            p.y+=_Score.z*(.081+.018*sin(_Score.w*2));
         }
         o.pos=TransformObjectToHClip(p);
         o.world=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);
         o.uv=float4(v.uv,v.data);o.fog=ComputeFogFactor(o.pos.z);return o;
      }
      float4 frag(F i):SV_Target
      {
         UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
         float3 n=SafeNormalize(i.n);
         float3 eye=GetWorldSpaceNormalizeViewDir(i.world);
         float rim=pow(1-saturate(abs(dot(n,eye))),2.4);
         float strip=dot(reflect(-eye,n),float3(.43,.82,-.374));
         float sheen=exp2(-95*(strip-.4)*(strip-.4));
         float near=_Score.x, energy=_Score.y;
         float glow=_Power*(.11+.36*near+(.32+.47*near)*energy);
         float l=.012+.018*abs(n.y)+.063*rim+.043*sheen;
         if(i.uv.z>3.5)l=.18+glow*(.65+rim*1.5+.4*sheen);
         else if(i.uv.z>2.5)l=.14+.3*rim+glow*(.38+sheen);
         else if(i.uv.z>1.5)
         {
             float edge=abs(i.uv.x*2-1);
             float thick=max(.002,fwidth(edge));
             float lip=smoothstep(.955-thick,.99,edge);
             float mid=1-smoothstep(.012,.035+thick,edge);
             float etch=pow(.5+.5*cos(68*edge+5*i.uv.y),6)*(1-smoothstep(.025,.12,thick));
             float accent=exp2(-14*(i.uv.y-.82)*(i.uv.y-.82));
             l=.04+.16*sheen+.38*rim+.075*i.uv.y+(.18+glow)*(.83*lip+.42*mid+.1*etch+.16*accent);
         }
         else if(i.uv.z>.5)l=.12+.33*rim+.15*sheen+glow*.27;
         float3 tint=IrisPearl;
         if(i.uv.z>3.5) tint=lerp(IrisIce,IrisPearl,.63*near);
         else if(i.uv.z>2.5) tint=lerp(IrisViolet,IrisRose,saturate(near*.43+energy*.32+_FloraIris.w*.4));
         else if(i.uv.z>1.5)
         {
             float ridge=smoothstep(.87,1,abs(i.uv.x*2-1));
             tint=lerp(IrisIndigo,IrisViolet,saturate(i.uv.y+.25*near));
             tint=lerp(tint,IrisIce,saturate(.72*rim+.92*ridge+.12*sheen));
         }
         else if(i.uv.z>.5) tint=IrisIce;
         else tint=float3(.38,.5,.91);
         float3 result=lerp(min(l,2.1).xxx,min(l*tint,2.1),_FloraIris.x);
         // The musical answer rises from the foot to the glass grain and fades
         // before the next sculpture reaches maximum opening.
         float note=_Relay*smoothstep(.42,.64,i.world.y)*_Power;
         float3 response=lerp(float3(.03,1.15,1.06),float3(.54,1.36,1.49),rim);
         float3 treat=lerp(float3(1,1,1),response,_FloraIris.x);
         result=lerp(result,result*treat,.84*saturate(note));
         result+=note*treat*(i.uv.z>3.5 ? .89 : i.uv.z>2.5 ? .58 : .21+.27*rim);
         return float4(MixFog(result,i.fog),1);
      }
      ENDHLSL
    }
 }
 Fallback Off
}
