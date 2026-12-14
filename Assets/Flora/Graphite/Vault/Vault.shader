Shader "Flora/Vault / folded concrete"
{
 Properties
 {
    [NoScaleOffset] _Stone("Cast concrete",2D)="gray"{}
    [NoScaleOffset][Normal] _Pits("Cast grain",2D)="bump"{}
    [NoScaleOffset] _Rough("Pore roughness",2D)="gray"{}
    _Cut("Formwork metres",Range(1.5,6))=3.72
    _Sky("Reflected skylight",Range(0,2))=1
    _Foot("Low grazing light",Range(0,2))=.92
    _Pulse("Reflected sound",Range(0,1.4))=.85
    [HideInInspector] _FloraBrightness("Gallery brightness",Float)=1
 }
 SubShader
 {
   Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
   Cull Off ZWrite On
   Pass
   {
     Tags {"LightMode"="UniversalForwardOnly"}
     HLSLPROGRAM
     #pragma target 4.0
     #pragma multi_compile_instancing
     #pragma multi_compile_fog
     #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
     #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
     #pragma vertex Vertex
     #pragma fragment Surface
     #include "../Iris.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
      #include "../Noir/Noir.hlsl"
     CBUFFER_START(UnityPerMaterial)
     float _Cut,_Sky,_Foot,_Pulse,_FloraBrightness;
     CBUFFER_END
     TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
     TEXTURE2D(_Pits); SAMPLER(sampler_Pits);
     TEXTURE2D(_Rough); SAMPLER(sampler_Rough);
     float4 _FloraFinish;
     struct Input{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;float4 section:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
     struct Varyings{float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 t:TEXCOORD2;float2 uv:TEXCOORD3;float4 section:TEXCOORD4;float fog:TEXCOORD5;UNITY_VERTEX_OUTPUT_STEREO};
     Varyings Vertex(Input i){
        Varyings v;UNITY_SETUP_INSTANCE_ID(i);ZERO_INITIALIZE(Varyings,v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(v);
        v.p=TransformObjectToWorld(i.p.xyz);v.clip=TransformWorldToHClip(v.p);
        v.n=TransformObjectToWorldNormal(i.n);v.t=float4(TransformObjectToWorldDir(i.t.xyz),i.t.w*GetOddNegativeScale());
        v.uv=i.uv;v.section=i.section;v.fog=ComputeFogFactor(v.clip.z);return v;
     }
     float bell(float d){return exp2(-d*d);}
     half4 Surface(Varyings i):SV_Target
     {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 p=i.p,g=SafeNormalize(i.n);
        float3 t=SafeNormalize(i.t.xyz),b=SafeNormalize(cross(g,t))*i.t.w;
        float3 eye=GetWorldSpaceNormalizeViewDir(p);
        float2 uv=i.uv/_Cut+float2(sign(p.x)*.234,.41);
        float2 micro=uv*float2(1.7,1.42);
        float3 src=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,uv).rgb;
        float macro=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(-uv.y,uv.x)*.323+.42).g;
        float rough=SAMPLE_TEXTURE2D(_Rough,sampler_Rough,uv).r;
        float2 pores=UnpackNormal(SAMPLE_TEXTURE2D(_Pits,sampler_Pits,uv)).xy;
        float2 tooth=UnpackNormal(SAMPLE_TEXTURE2D(_Pits,sampler_Pits,micro.yx)).yx;
        float2 d=(pores*.72+tooth*.34)*(.42+.58*_FloraFinish.x);
        float3 n=SafeNormalize(g+t*d.x+b*d.y);
        float3 steel=float3(.66,.76,.79), castTone=float3(.43,.53,.57);
        float depth=i.section.x, lip=i.section.y, wall=i.section.z, back=i.section.w;
        float h=p.y;
        float shade=1-.43*depth;
        float3 zenith=SafeNormalize(float3(-.32*sign(p.x),.66,-.71));
        float3 bounce=SafeNormalize(float3(-.14*sign(p.x),-.13,.98));
        float bounceFace=saturate(dot(n,bounce));
        float soft=saturate(dot(n,zenith));
        float pool=bell((h-5.4)/6.1);
        float hot=saturate(.16+dot(n,SafeNormalize(float3(-.13*sign(p.x),-.18,-.93))));
        float lamp=0;
        #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
          InputData inputData=(InputData)0;
          inputData.positionWS=p;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
          uint count=GetAdditionalLightsCount();
          LIGHT_LOOP_BEGIN(count)
              Light lt=GetAdditionalLight(lightIndex,p);
              lamp+=dot(lt.color,float3(.21,.72,.07))*lt.distanceAttenuation*saturate(dot(n,lt.direction));
          LIGHT_LOOP_END
        #endif
        // A broad silver bounce rolls down into the hollows, against the grain.
        // The edge of the partial roof is open to darkness, not an emissive rim.
        float well=bell((h-8.9)/6.9)*(.31+.69*wall);
        float reflected=_Sky*(well*(.021+.123*soft+.063*hot*hot)+.082*pool*bounceFace+.058*lip);
        float low=_Foot*(.033*bell((h-.62)/.82)*(.26+.74*soft)+.029*hot*bell((h-1.3)/1.5));
        // No grazing source points at the end walls. Keep a dark proscenium
        // behind the iris and let the two sideways bounces model the vault.
        float gallery=lerp(.19,.76,wall);
        float occlusion=gallery*shade*(.42+.58*smoothstep(0,.84,h))*(1-.56*back);
        float albedo=clamp(.13+1.84*src.g+.64*macro+dot(d,float2(-1.47,1.19)),.37,1.36);
        float3 ray=reflect(-eye,n);
        float grazing=pow(saturate(1-abs(dot(n,eye))),4);
        float shine=bell((ray.y-.09)/(.095+.18*rough))*grazing;
        float3 rgb=(castTone*(.009+reflected+low+.095*lamp/(1+.7*lamp))*albedo+steel*.013*shine)*occlusion;
        // Sparse tie impressions in the same measured arc-length coordinates.
        float2 spacing=float2(1.51,1.23);
        float2 f=(frac((i.uv+float2(.37,.44))/spacing)-.5)*spacing;
        float aa=max(.0001,max(fwidth(i.uv.x),fwidth(i.uv.y)));
        float bore=length(f);
        float tie=(1-smoothstep(.013,.017+aa,bore))*(1-smoothstep(.013,.07,aa));
        rgb*=1+tie*(.28-.96*(1-smoothstep(.009,.014+aa,bore)));
        float arris=abs(frac((i.uv.x+.37)/(spacing.x*2)+.5)-.5)*spacing.x*2;
        rgb*=1-.32*(1-smoothstep(.002,.004+aa,arris))*(1-smoothstep(.01,.038,aa));
        if(_FloraTransit.y>0)
        {
            float z=p.z-_FloraTransit.x-(p.x<0?.39:-.39);
            float lift=h-.82-2.7*_FloraTransit.w;
            float path=z-.3*lift;
            float trace=bell((lift-.32*sin(z*1.34))/.058)*bell(z/2.45);
            float field=bell(lift/1.14)*bell(path/1.23);
            float3 wave=IrisIce*(.17*field+.39*trace+.094*bell((h-.08)/.24)*bell(path/2.85));
            wave+=IrisViolet*.083*bell((lift-1.55)/2.85)*bell((path-.65)/.73);
            rgb+=_Pulse*_FloraTransit.y*wall*albedo*occlusion*wave*1.23;
        }
        float3 result=lerp(IrisInk,MixFog(rgb*_FloraBrightness,i.fog),1-smoothstep(11.2,23.3,h));
        
        if(_NoirFill.w>.5)
        {
            // A fixed pool catches sky-facing folds, not polished highlights.
            float lift=bell((h-8.6)/4.4)*wall*(1-depth)*saturate(abs(n.z)*1.44);
            result*=.84+.17*soft;
            result+=NoirTint(float3(.012,.021,.023))*lift*_NoirFill.y*(1+.25*_NoirBand.x)*_FloraBrightness;
            result=NoirAir(result,p);
        }

        return half4(lerp(dot(result,float3(.21,.72,.07)).xxx,result,_FloraIris.x),1);
     }
     ENDHLSL
   }
 }
 Fallback Off
}
