// FLORA / Theatre fan. Projection-space extrusion adapted from the MIT-licensed
// VolumetricLinesUnity URP _SingleLineShader.hlsl and SingleLine-TextureAdditive.shader.
// Copyright (c) 2016 Johannes Unterguggenberger. See LICENSE.txt and Source.md.
// Concept: Sebastien Hillaire; Unity port: Johannes Unterguggenberger;
// thanks to Michael Probst, Mistale, and Lex Darlog (DRL).
Shader "Flora/Silver fans"
{
    Properties
    {
        [HideInInspector] _Mix("Bass, air, left, right",Vector)=(.16,.12,0,0)
        [HideInInspector] _Cue("Sweep, width, rest, quality",Vector)=(.83,1,.18,1)
        [HideInInspector] _Trace("Sweep and impulse",Vector)=(1,1,0,0)
        [HideInInspector] _Gain("Power",Float)=.94
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+3" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" "DisableBatching"="True"}
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One
        ColorMask RGB
        Pass
        {
            Name "Silver fans"
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "../Iris.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Mix, _Cue, _Trace;
                float _Gain;
            CBUFFER_END
            struct Input
            {
                float4 vertex:POSITION;
                float2 texcoord:TEXCOORD0; // [0,1] along, [-1,1] across
                float3 otherPos:TEXCOORD1;
                float4 fan:TEXCOORD2;      // side, row, width, intensity
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float4 signal:TEXCOORD1;
                float3 positionWS:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                ZERO_INITIALIZE(Output,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float side=v.fan.x;
                float row=v.fan.y;
                // Successive reeds respond a fraction of a beat after the inner pair.
                float t=saturate(v.texcoord.x);
                float bass=_Mix.x, air=_Mix.y;
                float push=side<0?_Mix.z:_Mix.w;
                float wave=_Trace.x*1.56-.08*side*_Trace.y-row*.104;
                float lag=saturate(wave);
                float strike=sin(3.14159265*lag)*_Trace.z;
                float rise=sin(t*3.14159265);
                float flex=(.28*bass+.33*strike+.15*push)*_Cue.x;
                float3 shift=float3(-side*flex*rise*(1-.14*row),.17*strike*rise,.08*air*rise);
                float3 a=v.vertex.xyz+shift;
                float3 b=v.otherPos+shift;
                float4 csPos=TransformObjectToHClip(a);
                float4 csPos_other=TransformObjectToHClip(b);
                // MIT extrusion: carry the opposite point per vertex, offset in
                // homogeneous clip space and correct the projected aspect ratio.
                // Work before the perspective divide to handle near-plane crossings.
                float projScale=abs(unity_CameraProjection._m11)*.5;
                float aspectRatio=abs(unity_CameraProjection._m11/unity_CameraProjection._m00);
                float scaledLineWidth=v.fan.z*_Cue.y*projScale*(1+.09*bass+.18*push);
                float2 lineDirProj=(csPos.xy*csPos_other.w-csPos_other.xy*csPos.w)*float2(aspectRatio,1);
                lineDirProj*=rsqrt(max(dot(lineDirProj,lineDirProj),.000001));
                float2 offset=v.texcoord.y*float2(lineDirProj.y,-lineDirProj.x)*scaledLineWidth;
                csPos.x+=offset.x/aspectRatio;
                csPos.y+=offset.y;
                o.pos=csPos; o.uv=v.texcoord;
                o.positionWS=TransformObjectToWorld(a);
                float echo=exp2(-row*.69);
                float level=.95*_Cue.z+.27*bass+.51*strike+.21*air*smoothstep(.1,3.2,row);
                o.signal=float4(v.fan.w*level*_Gain*echo,row,strike,wave);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=saturate(i.uv.x);
                float s=abs(i.uv.y);
                float aa=max(.001,fwidth(i.uv.y)*.58);
                float radius=lerp(.034,.017,saturate(i.signal.y*.32));
                float core=(1-smoothstep(max(0,radius-aa),radius+aa,s))*min(1,radius/aa);
                float mist=(.084*exp2(-s*s*51)+.019*exp2(-s*s*6.3))*(1-smoothstep(.73,1,s));
                float ends=smoothstep(.015,.17,t)*(1-smoothstep(.64,1,t));
                float d=t-i.signal.w;
                float glint=exp2(-d*d*95)*i.signal.z;
                float falloff=(.98-.28*t)*(1+.64*glint);
                float nearFade=smoothstep(.85,3.0,distance(i.positionWS,GetCameraPositionWS()));
                half x=min(1.5,(core+mist)*i.signal.x*ends*falloff*nearFade);
                float rim=saturate(.18*i.signal.y+.6*t);
                float3 band=lerp(IrisIce,IrisViolet,rim);
                float3 rimLight=lerp(band,IrisPearl,.21*(1-_FloraIris.z));
                float3 ribbon=lerp(rimLight,IrisRose,.8*glint*_FloraIris.w);
                // Only the outer three ribs collect the last part of the wall impulse.
                float echoRise=saturate((_FloraTransit.w-.58)*2.6);
                float echoDist=t-(.075+.77*echoRise-.04*(4-i.signal.y));
                float afterglow=_FloraTransit.z*smoothstep(1.3,3.9,i.signal.y)*exp2(-echoDist*echoDist*25);
                float carried=(core+mist*1.9)*afterglow*1.36*_Gain*ends*nearFade;
                half3 rgb=lerp(x.xxx, x*ribbon*(1.34+.64*_FloraIris.z), _FloraIris.x);
                rgb+=carried*lerp(float3(1,1,1),IrisIce,_FloraIris.x);
                return half4(min(rgb,2.5),0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

