Shader "Flora/ASH / architectural bays"
{
    Properties
    {
        [Header(Architectural light)]
        _Grazing("Grazing pools",Range(0,1.8))=1
        _Inlay("Silver inscriptions",Range(0,1.5))=.84
        _Bass("Reflected wave",Range(0,1.2))=.92
        [Header(Mineral surfaces)]
        [NoScaleOffset] _Matrix("Cast graphite",2D)="gray"{}
        [NoScaleOffset][Normal] _Relief("Concrete grain",2D)="bump"{}
        [NoScaleOffset] _Basalt("Basalt, 1.8 m",2D)="gray"{}
        [NoScaleOffset][Normal] _Pits("Basalt normal",2D)="bump"{}
        [NoScaleOffset] _Pores("Basalt roughness",2D)="gray"{}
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
            CBUFFER_START(UnityPerMaterial)
                float _Grazing,_Inlay,_Bass,_FloraBrightness;
            CBUFFER_END
            TEXTURE2D(_Matrix); SAMPLER(sampler_Matrix);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            TEXTURE2D(_Basalt); SAMPLER(sampler_Basalt);
            TEXTURE2D(_Pits); SAMPLER(sampler_Pits);
            TEXTURE2D(_Pores); SAMPLER(sampler_Pores);
            float4 _FloraFinish;
            TEXTURE2D(_FloraSteelRough); SAMPLER(sampler_FloraSteelRough);
            TEXTURE2D(_FloraSteelNormal); SAMPLER(sampler_FloraSteelNormal);
            struct Input {float4 p:POSITION; float3 n:NORMAL;float4 motif:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 clip:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1;float4 motif:TEXCOORD2;float fog:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vertex(Input i)
            {
                Varyings v;UNITY_SETUP_INSTANCE_ID(i);ZERO_INITIALIZE(Varyings,v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(v);
                v.p=TransformObjectToWorld(i.p.xyz);v.clip=TransformWorldToHClip(v.p);
                v.motif=i.motif;v.n=TransformObjectToWorldNormal(i.n);v.fog=ComputeFogFactor(v.clip.z);
                return v;
            }
            float bell(float d){return exp2(-d*d);}
            float hair(float x,float w)
            {
                float a=max(fwidth(x),.0001);
                return min(1,2*w/a)*(1-smoothstep(max(0,w-a*.45),w+a*.45,abs(x)));
            }
            half4 Surface(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p=i.p,n=SafeNormalize(i.n),eye=GetWorldSpaceNormalizeViewDir(p);
                n=dot(n,eye)<0 ? -n : n;
                float material=i.motif.x,q=i.motif.y;
                float h=p.y, z=p.z-i.motif.z, x=abs(z), width=i.motif.w;
                float2 plane=float2(p.z,h);
                float2 uv=plane/3.62+q*float2(.37,.94);
                float albedo=1,satin=.66;
                float2 grain=0;
                float3 ice=float3(.76,.84,.85);
                float3 ink=float3(.34,.48,.53);
                float3 rgb=0;
                float isCast=0;
                // Rows carry their own UV offset. Only the narrow low courses are basalt.
                if(material<.5)
                {
                    float castTone=SAMPLE_TEXTURE2D(_Matrix,sampler_Matrix,uv).g;
                    grain=UnpackNormal(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv)).xy*.83;
                    albedo=clamp(.46+castTone*1.62,.56,1.38);
                    isCast=1;
                }
                else if(material<1.5)
                {
                    float2 st=plane/1.8+q*float2(1.4,.7);
                    float rock=SAMPLE_TEXTURE2D(_Basalt,sampler_Basalt,st).g;
                    grain=UnpackNormal(SAMPLE_TEXTURE2D(_Pits,sampler_Pits,st)).xy*.76;
                    satin=SAMPLE_TEXTURE2D(_Pores,sampler_Pores,st).r;
                    albedo=clamp(.22+rock*7.4,.2,1.41);
                }
                else if(_FloraFinish.x>.5)
                {
                    float2 brush=plane.yx*float2(.53,1.47);
                    grain=UnpackNormal(SAMPLE_TEXTURE2D(_FloraSteelNormal,sampler_FloraSteelNormal,brush)).yx*.55;
                    satin=SAMPLE_TEXTURE2D(_FloraSteelRough,sampler_FloraSteelRough,brush).r;
                }
                float3 original=n;
                n=SafeNormalize(n+float3(0,grain.y,grain.x));
                float3 r=reflect(-eye,n);
                float side=sign(p.x);
                float orient=dot(n,float3(-side*.25,.39,-.88));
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
                float foot=bell((h-.27)/.8)*bell(x/(width*.72));
                float nimbus=bell((h-1.25)/1.6)*bell((z+.14)/.76);
                float grazing=bell((z+width-.19)/(.18+.081*h))*bell((h-3)/4.96);
                float high=bell((h-7.8)/4.6)*bell(x/(width*.8));
                float exposure=.014+.082*lamp/(1+.72*lamp)+_Grazing*(.08*foot+.044*nimbus+.087*grazing+.043*high);
                float ledge=saturate((abs(p.x)-16.925)*3.25);
                float ao=1-.38*ledge;
                float3 reflected=0;
                float depth=p.z-_FloraTransit.x-(p.x<0?.39:-.39);
                float lift=h-.82-2.7*_FloraTransit.w;
                float path=depth-.3*lift;
                float traceValue=bell((lift-.32*sin(depth*1.34))/.052)*bell(depth/2.45);
                float field=bell(lift/1.14)*bell(path/1.23);
                float wake=_FloraTransit.y*_Bass;
                reflected=IrisIce*(.17*field+.45*traceValue+.094*bell((h-.08)/.24)*bell(path/2.85));
                reflected+=IrisViolet*.083*bell((lift-1.55)/2.85)*bell((path-.65)/.73);
                float spark=bell((r.y-.43)/(.036+.17*satin));
                float strip=bell((r.y+.12)/(.023+.12*satin));
                if(material<1.5)
                {
                    float shade=clamp(.76+orient*.83+dot(grain,float2(-1.4,.85)),.16,1.58);
                    float2 edge=float2(width-x,min(abs(h-1.13),abs(h-4.52)));
                    float reveal=1-.69*bell(edge.x/.086)-.38*bell(edge.y/.058);
                    rgb=(ink*exposure*shade+reflected*wake)*albedo*max(.16,reveal)*ao;
                    rgb+=ice*(spark*.027+strip*.011)*(1-satin);
                    if(isCast>.5)
                    {
                        // Scribed, doubled ogives. A single raised silver arris catches
                        // the travelling wave without filling the panel with light.
                        float t=saturate((h-1.4)/7.6);
                        float arc=width*(.82-.77*pow(t,2.72));
                        float a=x-arc;
                        float etch=hair(a,.009)+.73*hair(a+.058,.004);
                        float key=hair(a-.019,.0035);
                        float quiet=smoothstep(1.38,1.72,h)*(1-smoothstep(8.4,9,h));
                        rgb*=1-.73*etch*quiet;
                        rgb+=ice*.057*key*quiet*_Inlay;
                        float2 eyelet=float2(z,(h-2.17)*.81);
                        float d=length(eyelet),phase=atan2(eyelet.y,eyelet.x+.00001);
                        float petals=.23+.089*cos(9*phase+q*PI);
                        float leaf=hair(d-petals,.0045)+.6*hair(d-petals+.047,.003);
                        float orbit=hair(d-.392,.0027)+hair(d-.421,.0038);
                        rgb+=ice*(.043*leaf+.057*orbit)*_Inlay*(.74+.22*q+.57*field*wake);
                    }
                }
                else
                {
                    float rim=pow(1-saturate(abs(dot(original,eye))),3);
                    float finish=material>3.5?.31:(material>2.5?1:.56);
                    rgb=ink*(.018+exposure*.45)+ice*(.013+.049*rim+.13*spark+.047*strip)*finish;
                    rgb*=.65+.35*saturate(orient);
                    rgb+=reflected*wake*.26;
                    if(material>2.5 && material<3.5)
                        rgb+=ice*_Inlay*(.049+.085*grazing+.028*foot+.055*wake*bell(path/1.7));
                }
                float fade=1-smoothstep(9.5,21.7,h);
                rgb=lerp(IrisInk,MixFog(rgb*_FloraBrightness,i.fog),fade);
                return half4(lerp(dot(rgb,float3(.21,.72,.07)).xxx,rgb,_FloraIris.x),1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
