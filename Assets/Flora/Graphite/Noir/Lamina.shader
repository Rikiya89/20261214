Shader "Flora/Noir/Lamina"
{
    Properties
    {
        [Enum(Botanical,0,Ring,1,Floor,2,Particle,3,Seed,4)] _Mode("Surface mode", Float) = 0
        _BaseColor("Base", Color) = (.18,.18,.18,1)
        _EdgeColor("Edge", Color) = (.92,.92,.92,1)
        [HDR] _EmissionColor("Emission colour", Color) = (1,1,1,1)
        _Emission("Emission", Range(0,2)) = .45
        _Opacity("Optical density", Range(0,1)) = .94
        _Metallic("Metallic tint", Range(0,1)) = .18
        _Roughness("Roughness", Range(0,1)) = .42
        _Fresnel("Fresnel power", Range(.4,8)) = 2.6
        _Thickness("Wire thickness",Range(.1,4)) = 1
        _Wire("Wire intensity",Range(0,1)) = .33
        _Displace("Surface movement",Range(0,.4))=.06
        _Phase("Phase offset",Range(0,1))=0
        _Motion("Motion",Range(0,1))=.6
        _Wave("Wave amplitude",Range(0,2))=.55
        _ZoneGain("Zone response",Range(0,1))=1
        [Toggle] _ZoneTransient("Percussion and shockwaves",Float)=1
        _LaminaRefraction("Refraction (px at 1080p)",Range(0,9))=4.5
        _LaminaDepth("Root absorption",Range(0,1))=.52
        [HideInInspector] _ZWrite("Depth write", Float)=1
        [HideInInspector] _FloraBus("Audio bus",2D)="black"{}
        [HideInInspector] _FloraState("Intensity Motion Wave Quality",Vector)=(1,1,1,1)
        [HideInInspector] _FloraSpeed("Speed",Float)=1
        [HideInInspector] _FloraBrightness("Brightness",Float)=1
        [HideInInspector] _FloraLocalPlayerPos("Observer",Vector)=(0,0,0,0)
        [HideInInspector] _Route0("Route 1",Vector)=(1,1,1,0)
        [HideInInspector] _Limit0("Limit 1",Vector)=(0,1,1,0)
        [HideInInspector] _Route1("Route 2",Vector)=(3,3,0.92,0)
        [HideInInspector] _Limit1("Limit 2",Vector)=(0,1,1,0)
        [HideInInspector] _Route2("Route 3",Vector)=(6,9,0.7,0)
        [HideInInspector] _Limit2("Limit 3",Vector)=(0,1,1,0)
        [HideInInspector] _Route3("Route 4",Vector)=(7,14,0.65,0)
        [HideInInspector] _Limit3("Limit 4",Vector)=(0,1,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex FloraVert
            #pragma fragment FloraGlassFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "../Iris.hlsl"
            #include "../../Shaders/Core/FloraSurface.hlsl"
            #include "Noir.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            // Each whorl is a thin sheet. The actual framebuffer shows through
            // between lobes. Only a fraction of the transmission is bent: URP's
            // existing opaque copy cannot contain the other transparent petals.
            float4 FloraGlassFrag(FloraOut i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world.xyz);
                float3 n=SafeNormalize(i.nrm.xyz);
                if(dot(n,v)<0) n=-n;
                float3 ray=reflect(-v,n);
                float f=saturate(dot(n,v));
                float rough=saturate(_Roughness);
                float rim=pow(1-f,max(.4,_Fresnel));
                float fresnel=.041+.959*rim;
                float radial=saturate(i.uv.z);
                float root=1-smoothstep(.025,.68,radial);
                float wire=saturate(_Wire+.6*i.data.w);
                float lipDistance=1-saturate(i.data.x);
                float lip=1-smoothstep(.002*_Thickness,.008*_Thickness+max(.0002,fwidth(i.data.x)),lipDistance);
                float bevel=1-smoothstep(.02,.108,lipDistance);
                float vein=abs(i.uv.x-.5);
                float rib=(1-smoothstep(.0005,.0035+max(.0001,fwidth(vein)),vein))*smoothstep(.12,.44,radial)*(1-smoothstep(.8,.96,radial));
                float cut=saturate(_LaminaDepth*(.87*root+.46*bevel+.18*rim));
                float focus=pow(1-radial,4);
                float air=saturate(.64*i.data.y+.55*_NoirBand.z);
                float tint=_FloraIris.x;
                float3 ice=lerp(1,float3(.49,.84,.98),tint);
                float3 pearl=lerp(1,float3(.87,.95,1.02),tint);
                float3 medium=lerp(1,lerp(float3(.49,.83,.96),float3(.12,.47,.61),cut),tint);
                float3 silver=_EdgeColor.rgb*lerp(ice,pearl,.36+.55*rim);
                float3 heart=lerp(pearl,IrisRose,tint*saturate(.46*_FloraIris.w));

                // Darker roots and a polished thin edge, not a luminous solid.
                float alpha=saturate(i.data.z*(.74+.50*rough)+.53*cut+.45*fresnel+.18*lip);
                float3 body=medium*(_BaseColor.rgb*(.32+.40*f)+.016+.015*_NoirBand.y);
                float3 result=body*alpha;
                result+=medium*cut*.016*(.58+.42*f);
                [branch] if(_FloraState.w>.5 && _LaminaRefraction>0 && _CameraOpaqueTexture_TexelSize.z>16)
                {
                    float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                    float2 viewSlope=TransformWorldToViewDir(n).xy;
                    float2 border=min(uv,1-uv);
                    float safe=smoothstep(.002,.024,min(border.x,border.y));
                    float2 shift=viewSlope*(_LaminaRefraction/1080)*float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1);
                    #if UNITY_UV_STARTS_AT_TOP
                    shift.y=-shift.y;
                    #endif
                    float3 refracted=SampleSceneColor(uv+shift*safe*(.67+cut));
                    float scatter=(1-alpha)*(.13+.22*cut+.10*bevel)*safe;
                    result+=min(refracted,2.5)*lerp(1,medium,.38+cut*.5)*scatter;
                    alpha+=scatter;
                }
                // Fine paired strip reflections resolved with pixel derivatives.
                float along=dot(ray,float3(.52,.814,-.259));
                float ridge=dot(ray,float3(-.708,.584,.398));
                float gleam=1-smoothstep(.003,.019+.44*min(.11,fwidth(ridge)),abs(ridge+.23));
                float window=smoothstep(-.34,.05,along)*(1-smoothstep(.67,.98,along));
                float aa=min(.07,.64*fwidth(along));
                float width=.008+.064*rough;
                float knife=1-smoothstep(.001,width+aa,abs(along-.39));
                float twin=1-smoothstep(.001,.36*width+aa,abs(along-.44));
                float shelf=exp2(-48*pow(abs(along-.37),2));
                float3 room=NoirRef(ray,rough+.095);
                float3 studio=NoirFilm(ray,rim,rough*.67,_NoirGlass.y);
                float intensity=(.75+.6*_Metallic)*(1-.58*rough);
                float3 mirror=studio*.82+room*pearl*(.43+1.8*rim);
                mirror+=silver*(.96*knife+.20*twin+.095*shelf)*(.52+.48*(1-f))*(.90+air);
                mirror+=pearl*(.76*gleam*window)*smoothstep(.17,.66,radial)*(.66+.68*air);
                mirror+=lerp(ice,pearl,f)*fresnel*(.13+.19*saturate(ray.y+.37));
                float thread=lip*(.19+.26*wire+.18*air)+.036*bevel+.036*wire*rib;
                thread*=.67+.33*smoothstep(.2,.68,radial);
                float spark=focus*_Emission*(.098+.27*max(lip,rim)+.25*knife)*(.86+.21*i.world.w+.18*_NoirBand.w);
                result+=(intensity*mirror+silver*thread+_EmissionColor.rgb*heart*spark)*_FloraBrightness;
                result+=FloraAccent(radial,thread)*_NoirMix.x*_FloraBrightness;
                result=lerp(result,NoirAir(result,i.world.xyz),alpha);
                return float4(MixFog(result,i.fogCoord),alpha);
            }
            ENDHLSL
        }
    }
    CustomEditor "FloraSurfaceInspector"
    Fallback Off
}

