Shader "Flora/Veil / vitreous lamina"
{
 Properties
 {
    [Enum(Off,0,On,1)] _Write("Depth",Float)=0
    _Weight("Density",Range(.2,1.5))=.89
    [HideInInspector] _OrbitSignal("Cage rotation glint tide",Vector)=(0,0,0,0)
    [HideInInspector] _StageTrim("Fixtures crown shafts brightness",Vector)=(1,1,1,1)
 }
 SubShader
 {
    Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" "DisableBatching"="True"}
    Blend One OneMinusSrcAlpha
    Cull Off ZWrite [_Write] ZTest LEqual
    Pass
    {
        Tags {"LightMode"="UniversalForwardOnly"}
        HLSLPROGRAM
        #pragma target 4.0
        #pragma vertex VeilVert
        #pragma fragment VeilFrag
        #pragma multi_compile_instancing
        #pragma multi_compile_fog
        #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
        #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
        #include "../Iris.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
      #include "../Noir/Noir.hlsl"
        CBUFFER_START(UnityPerMaterial)
           float4 _OrbitSignal,_StageTrim;
           float _Write,_Weight;
        CBUFFER_END
        struct InV {float4 p:POSITION;float3 n:NORMAL;float4 uv:TEXCOORD0;float4 score:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct OutV {float4 clip:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float4 uv:TEXCOORD2;float2 light:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
        float2 turn(float2 a,float ang){float s,c;sincos(ang,s,c);return float2(a.x*c-a.y*s,a.y*c+a.x*s);}
        OutV VeilVert(InV i){
            OutV o;UNITY_SETUP_INSTANCE_ID(i);ZERO_INITIALIZE(OutV,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 p=i.p.xyz,n=i.n;
            float bass=_OrbitSignal.x,t=_OrbitSignal.y,mid=_OrbitSignal.w;
            // The integral turn wraps every 2 pi. Periodic rate modulation keeps the
            // five phases continuous at the seam, without an independent clock.
            float phase=i.score.x, q=i.uv.y*2*PI;
            float hinge=sin(t+phase);
            float roll=i.score.y*t+i.score.z*(hinge-sin(phase));
            float sway=(.31*mid+.14*bass)*cos(t+phase);
            float bend=.5+.5*cos(q-2*t+phase);
            float aperture=i.score.w*bass*(.035+.094*bend)+.022*mid;
            p.xy*=1+aperture;
            p.z+=.043*i.score.w*bass*sin(q+phase-2*t);
            p.xy=turn(p.xy,roll);n.xy=turn(n.xy,roll);
            p.yz=turn(p.yz,sway);n.yz=turn(n.yz,sway);
            o.p=TransformObjectToWorld(p);o.clip=TransformWorldToHClip(o.p);
            o.n=TransformObjectToWorldNormal(n);
            o.uv=i.uv;o.light=float2(ComputeFogFactor(o.clip.z),bend);return o;
        }
        float bell(float a){return exp2(-a*a);}
        half4 VeilFrag(OutV i):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            float3 view=GetWorldSpaceNormalizeViewDir(i.p);
            float3 n=SafeNormalize(i.n);n*=dot(n,view)<0?-1:1;
            float3 ray=reflect(-view,n);
            float edge=pow(1-saturate(dot(n,view)),3.4);
            float lobe=dot(ray,float3(-.46,.79,-.405));
            float key=bell((lobe-.56)/.095);
            float soft=bell((ray.y-.25)/.43);
            float strip=bell((ray.y-.43)/.036)+.41*bell((ray.y+.18)/.072);
            float fill=0;
            #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
            InputData inputData=(InputData)0;
            inputData.positionWS=i.p;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clip);
            uint count=GetAdditionalLightsCount();
            LIGHT_LOOP_BEGIN(count)
                Light lt=GetAdditionalLight(lightIndex,i.p);
                fill+=dot(lt.color,float3(.21,.72,.07))*lt.distanceAttenuation*saturate(dot(n,lt.direction));
            LIGHT_LOOP_END
            #endif
            float face=saturate(.42+.57*n.y);
            float3 silver=float3(.86,.94,.96),pearl=float3(.98,.92,.84);
            float3 deep=float3(.025,.072,.083),steel=float3(.22,.46,.52);
            float u=i.uv.x,v=i.uv.y;
            float focus=pow(i.light.y,4);
            float weight=i.uv.w;
            float3 rgb;
            float alpha;
            if(_Write>.5)
            {
                float crease=bell((u-.21)/(.05+.55*fwidth(u)));
                float glint=_OrbitSignal.z*(.11+.61*focus);
                rgb=silver*(.086+.097*soft+.27*key+.54*strip+.15*edge+.16*crease+glint);
                rgb+=pearl*(.053*fill+.032*focus);
                rgb*=weight;
                alpha=1;
            }
            else
            {
                // Vary optical depth across the sculpted section. Two narrow
                // polished returns pick up the soft source without luminous tubes.
                float thick=sin(PI*u);
                float b=abs(2*u-1);
                float foot=bell((b-.895)/(.019+.29*fwidth(b)));
                float silk=bell((b-.58-.13*sin(2*PI*v))/.12);
                float ripple=pow(saturate(.5+.5*cos(87*b+4*sin(2*PI*v))),5)*(1-smoothstep(.018,.12,fwidth(b)));
                float3 tint=lerp(deep,steel,saturate(.13+.32*soft+.31*face+.11*silk));
                rgb=tint*(.69+.04*ripple+.38*edge);
                rgb+=silver*(.14*key+.53*strip+.083*foot+.12*edge+.03*fill);
                rgb+=pearl*.035*silk*soft;
                alpha=saturate(_Weight*weight*(.22+.24*thick+.36*edge+.32*strip+.13*key+.13*foot));
            }
            
            if(_NoirFill.w>.5)
            {
                float polish=_NoirGlass.y*(_Write>.5?.63:1.18);
                float film=.5+.5*sin(8*edge+3.7*ray.y);
                float3 tone=NoirTint(lerp(float3(.78,.95,1),float3(.98,.93,.88),film));
                rgb=rgb*lerp(1,tone,.46)+NoirFilm(ray,edge,_Write>.5?.32:.16,polish);
                if(_Write<.5)rgb+=NoirRef(ray,.21)*(.15+.17*edge)*polish;
                rgb=NoirAir(rgb,i.p);
            }

        rgb=lerp(dot(rgb,float3(.21,.72,.07)).xxx,rgb,_FloraIris.x);
            return half4(alpha*MixFog(rgb*_StageTrim.w,i.light.x),alpha);
        }
        ENDHLSL
    }
 }
 Fallback Off
}
