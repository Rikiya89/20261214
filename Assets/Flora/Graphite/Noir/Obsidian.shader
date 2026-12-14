Shader "Flora/Noir/Cut Obsidian"
{
    Properties
    {
        [Enum(Botanical,0,Ring,1,Floor,2,Particle,3,Seed,4)] _Mode("Surface mode", Float) = 0
        _BaseColor("Base", Color) = (.18,.18,.18,1)
        _EdgeColor("Edge", Color) = (.92,.92,.92,1)
        [HDR] _EmissionColor("Emission colour", Color) = (1,1,1,1)
        _Emission("Emission", Range(0,2)) = .45
        _Opacity("Optical density", Range(0,1)) = .94
        _Metallic("Strip polish", Range(0,1)) = .18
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
        _LaminaRefraction("Refraction (px at 1080p)",Range(0,3))=1.25
        _PaneScale("Rear depth multiplier",Range(.48,1.15))=1
        _PaneIOR("Index of refraction",Range(1.32,1.68))=1.5
        _PaneEdge("Cut edge absorption",Range(.1,1))=.61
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
        Cull Back ZWrite Off ZTest LEqual
        Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex ShellVert
            #pragma fragment FloraGlassFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "../Iris.hlsl"
            #include "../../Shaders/Core/FloraSurface.hlsl"
            #include "Noir.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            float _LaminaDepth, _LaminaRefraction;


            float _PaneScale, _PaneIOR, _PaneEdge;
            // Matched front/rear vertices share UVs, growth colour, normals
            // and one original deformation anchor. Never inflate the front.
            FloraOut ShellVert(FloraIn v, float4 anchor : TEXCOORD2)
            {
                // Keep both surfaces on the same original object-space path.
                v.vertex.xyz+=(_PaneScale-1)*(v.vertex.xyz-anchor.xyz);
                FloraOut o=FloraVert(v);
                // These two interpolators are free after FloraVert runs:
                // rear mask (sides interpolate 0..1), nominal path / 50 mm.
                o.nrm.w=anchor.w;
                o.uv.w=(.00016+saturate(min(8*v.uv.y,7.6*(1-v.uv.y)))*
                    (.038+.016*(1-v.uv.y)+.006*abs(v.uv.x-.5)))*20*_PaneScale;
                return o;
            }

            float4 FloraGlassFrag(FloraOut i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world.xyz);
                float3 face=SafeNormalize(i.nrm.xyz);
                float3 facet=SafeNormalize(cross(ddy(i.world.xyz),ddx(i.world.xyz)));
                float side=step(.0002,min(i.nrm.w,1-i.nrm.w));
                float3 n=lerp(face,facet,side);
                if(dot(n,v)<0)n=-n;
                float f=saturate(dot(n,v));
                float3 ray=reflect(-v,n);
                float rough=saturate(_Roughness);
                float eta=clamp(_PaneIOR,1.32,1.68);
                float f0=(eta-1)/(eta+1);
                float rim=pow(1-f,max(.4,_Fresnel));
                float F=lerp(f0*f0,1,rim);
                float radial=saturate(i.uv.z);
                float root=1-smoothstep(.035,.68,radial);
                float edge=saturate(i.data.x);
                float bevel=smoothstep(.88,.994,edge);
                float lip=1-smoothstep(.001*_Thickness,.005*_Thickness+fwidth(edge),1-edge);
                float wire=saturate(_Wire+.6*i.data.w);
                float air=saturate(.42*i.data.y+.48*_NoirBand.z);
                float3 ice=lerp(1,float3(.62,.845,.94),_FloraIris.x);
                float3 pearl=lerp(1,float3(.89,.97,1.01),_FloraIris.x);
                float3 edgeHue=lerp(1,float3(.25,.54,.66),_FloraIris.x);

                // Bounded Beer-like attenuation. Nominal thickness is real;
                // in-glass path is approximated, not traced to the back surface.
                float distanceInGlass=clamp(i.uv.w*rsqrt(max(.32,1-(1-f*f)/(eta*eta))),.06,1.64);
                float sigma=.48*i.data.z+_LaminaDepth*(.46*root+.078*bevel)+side*_PaneEdge;
                float absorb=1-exp(-distanceInGlass*sigma);
                float alpha=min(.88,absorb+(1-absorb)*(.83*F+.046*lip));
                float3 tint=lerp(ice,edgeHue,saturate(.9*absorb+.33*side));
                float3 color=(.36*_BaseColor.rgb+.009)*absorb*tint;
                // Use the existing opaque copy only. Transparent whorls remain
                // visible via premultiplied blending, never sampled as a backdrop.
                [branch] if(_FloraState.w>.5&&_LaminaRefraction>0&&_CameraOpaqueTexture_TexelSize.z>16)
                {
                    float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                    float2 slope=TransformWorldToViewDir(n).xy;
                    float2 border=min(uv,1-uv);
                    float safe=smoothstep(.002,.024,min(border.x,border.y));
                    #if UNITY_UV_STARTS_AT_TOP
                    slope.y=-slope.y;
                    #endif
                    float2 shift=slope*float2(_ScaledScreenParams.y/_ScaledScreenParams.x,1)*(_LaminaRefraction/1080);
                    float3 under=SampleSceneColor(uv+shift*safe*min(distanceInGlass,1.25));
                    float sampleWeight=(1-alpha)*safe*(.071+.125*absorb);
                    color+=min(under,2.25)*lerp(1,tint,.34+absorb*.45)*sampleWeight;
                    alpha+=sampleWeight;
                }

                // Room reflection plus two long window cards in reflected
                // direction. Angles and perspective move them; no phase clock.
                float3 room=NoirRef(ray,rough+.04);
                float along=dot(ray,float3(.52,.814,-.259));
                float ridge=dot(ray,float3(-.708,.584,.398));
                float aa=min(.08,.52*fwidth(along));
                float width=.005+.078*rough;
                float strip=1-smoothstep(.001,width+aa,abs(along-.39));
                float echo=1-smoothstep(.001,.41*width+aa,abs(along-.435));
                float transverse=1-smoothstep(.003,.017+.35*min(.13,fwidth(ridge)),abs(ridge+.23));
                float window=smoothstep(-.34,.05,along)*(1-smoothstep(.67,.98,along));
                float sweep=exp2(-110*pow(abs(along-.385),2));
                float3 cards=pearl*(strip*1.19+echo*.24+.092*sweep)+ice*(transverse*window*.76);
                float3 glint=cards*(.17+.70*(1-f)+.23*F)*(.95+.28*air)*(.8+.7*_Metallic)*(1-.55*rough);
                float3 silver=room*pearl*(.43+3.6*F+.16*side)+glint;
                silver+=ice*F*(.10+.22*saturate(ray.y+.63));
                silver+=ice*F*(.16+.25*saturate(ray.y+.35));
                float seam=pow(saturate(abs(i.nrm.w*2-1)),5);
                float cutLight=side*(.124+.26*seam+.10*saturate(ray.y));
                silver+=_EdgeColor.rgb*(edgeHue*cutLight+ice*lip*(.085+.106*wire)*(1-side));
                float heart=pow(1-radial,4)*_Emission*(.072+.15*rim)*(.87+.13*i.world.w);
                color+=(silver+_EmissionColor.rgb*heart)*_FloraBrightness;
                color=lerp(color,NoirAir(color,i.world.xyz),alpha);
                return float4(MixFog(color,i.fogCoord),alpha);
            }
            ENDHLSL
        }
    }
    CustomEditor "FloraSurfaceInspector"
    Fallback Off
}

