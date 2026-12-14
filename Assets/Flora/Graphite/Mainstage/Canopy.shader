Shader "Flora/Iris | Canopy"
{
 Properties
 {
    [HideInInspector] _StageSignal("Phrase hit air phase",Vector)=(0,0,0,0)
    [HideInInspector] _StageTrim("Fixtures crown shafts brightness",Vector)=(1,1,1,1)
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+6"}
    Blend One One
    Cull Off ZWrite Off ZTest LEqual ColorMask RGB
    Pass
    {
      Tags {"LightMode"="SRPDefaultUnlit"}
      HLSLPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #pragma multi_compile_instancing
      #include "../Iris.hlsl"
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
      CBUFFER_START(UnityPerMaterial)
       float4 _StageSignal, _StageTrim;
      CBUFFER_END
      struct V {float4 p:POSITION;float2 uv:TEXCOORD0;float4 data:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
      struct F {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 uv:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
      F vert(V v)
      {
        F o;UNITY_SETUP_INSTANCE_ID(v);ZERO_INITIALIZE(F,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float u=v.uv.x*2-1,t=v.uv.y,row=v.data.y;
        float3 p=v.p.xyz;
        float sway=.32*sin(_StageSignal.w*1.4+row*.7);
        p.x+=sign(p.x)*t*(sway+(.21+.64*row)*_StageSignal.x);
        o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);
        o.uv=float4(u,t,row,v.data.z);return o;
      }
      half4 frag(F i):SV_Target
      {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float s=i.uv.x,t=i.uv.y,row=i.uv.z;
        float power=_StageSignal.x;
        float peak=smoothstep(.38,.95,power);
        float cone=(.094*exp2(-8*s*s)+.033*exp2(-49*s*s))*smoothstep(0,.12,t)*pow(saturate(1-t),1.3);
        float sweep=(.69+.31*cos(_StageSignal.w*3-row*5));
        float intensity=cone*sweep*(_StageSignal.x*.19+peak*.94+.081*_StageSignal.y);
        intensity*=_StageTrim.z*_StageTrim.w*smoothstep(2,6,distance(GetCameraPositionWS(),i.world));
        float3 tint=lerp(IrisIce,lerp(IrisViolet,IrisPearl,.24*peak),row);
        return half4(intensity*lerp(float3(1,1,1),tint,_FloraIris.x),0);
      }
      ENDHLSL
    }
 }
 Fallback Off
}