Shader "Flora/Moon silk"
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
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Cull Off ZWrite On
        Blend Off
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex FloraVert
            #pragma fragment FloraGlassFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Iris.hlsl"
        #include "../Shaders/Core/FloraSurface.hlsl"
      #include "Noir/Noir.hlsl"

            // Opaque optical approximation: one depth-writing pass, no screen copy or extra lights.
            // FloraVert retains the four channel mappings and the original instanced stereo path.
            float4 FloraGlassFrag(FloraOut i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eyeWS = GetWorldSpaceNormalizeViewDir(i.world.xyz);
                float3 n = SafeNormalize(i.nrm.xyz);
                float3 ray = reflect(-eyeWS, n);
                float facing = saturate(abs(dot(n, eyeWS)));
                float rim = pow(1.0 - facing, max(.4, _Fresnel));
                float rough = saturate(_Roughness);
                float density = saturate(i.data.z);
                float radial = saturate(i.uv.z);
                float energy = saturate(i.data.y);
                float pulse = saturate(i.world.w);
                float wire = saturate(_Wire + .6 * i.data.w);
                float3 silver = _EdgeColor.rgb;

                // Broad overhead reflection and a thin, oblique studio strip. Double-sided
                // reflections are invariant under flipping the face normal.
                float horizon = dot(ray, float3(.192, .962, -.193));
                float strip = abs(horizon - .28);
                float aa = max(.0001, fwidth(horizon));
                float width = .018 + .115 * rough;
                float softbox = 1.0 - smoothstep(width * .18, width + aa, strip);
                float sky = smoothstep(.3, .97, horizon);
                float3 body = _BaseColor.rgb * (.32 + .52 * facing + .31 * sky);
                body *= lerp(1.40, .78, density);
                body += silver * (.045 * sky + softbox * (.18 - .10 * rough)) * (.56 + .44 * _Metallic);

                // UV1 radius isolates the heart. Color.b is the designed boundary of
                // both petal blades and superformula shells, avoiding false shell seams.
                float edgeAA = max(.0002, fwidth(i.data.x));
                float edgeDistance = 1.0 - saturate(i.data.x);
                float lip = 1.0 - smoothstep(.005 * _Thickness, .009 * _Thickness + edgeAA, edgeDistance);
                float veinX = i.uv.x - .5;
                float vein = 1.0 - smoothstep(.001 * _Thickness, .003 * _Thickness + max(.0001, fwidth(veinX)), abs(veinX));
                vein *= step(.5, _FloraState.w) * smoothstep(.08, .4, i.uv.y) * (1.0 - smoothstep(.75, 1.0, i.uv.y));
                float phase = 6.283185 * (i.uv.w + _Phase) + 8.0 * i.uv.y - 1.15 * _Time.y * _FloraSpeed * _FloraState.y;
                float sparkle = energy * (.5 + .5 * cos(phase));
                float trace = lip * (.24 + .34 * wire + .29 * sparkle) + vein * wire * (.11 + .23 * sparkle);
                float edgeLight = max(.69 * rim, trace) * (.8 + .20 * density);
                // Folded silk: anti-aliased ribs along the blade, never a whole-surface flash.
                float widthX = abs(veinX)*2;
                float groove = (widthX + .126*sin(4.2*i.uv.y)) * 7;
                float fine = pow(saturate(.5+.5*cos(6.283185*groove)),8);
                fine *= 1-smoothstep(.08,.4,fwidth(groove));
                float silk = smoothstep(.1,.74,radial)*(1-smoothstep(.84,1,radial));
                float penumbra = .38+.62*smoothstep(.09,.89,radial);
                float wash = saturate(.45*sky+.55*facing);
                float spine = (1-smoothstep(.002,.015+fwidth(veinX),abs(veinX)))*silk;
                float sheen = (.029+.064*wash+.13*energy)*fine*silk;
                float glaze = .18+.64*smoothstep(.18,1.2,_Emission);
                float3 rgb = min(body*penumbra*glaze+silver*(edgeLight+.55*sheen+spine*.14+silk*wash*.026*glaze),.98);

                // Values above unity are reserved for materials explicitly designated
                // as the core. Upper-band activity moves the glint, not the body.
                float heart = 1.0 - smoothstep(.08, .74, radial);
                float coreGain = max(0.0, _Emission - 1.0);
                float coreMask = saturate(.13 + .93 * max(lip, rim) + .26 * softbox + .16 * vein);
                float core = heart * coreMask * (2.38 + .55 * energy + .38 * pulse) * coreGain;
                rgb = min(rgb * _FloraBrightness, .99) + _EmissionColor.rgb * min(3.25, core * _FloraBrightness);
                if (_FloraIris.x > 0)
                {
                    // Light travelling through the lamina turns blue in the folds,
                    // blue steel at the tips. Only the narrow lip and central vein catch the air.
                    float hero = 1-smoothstep(4,15,abs(i.world.z-52));
                    float tint = (.64+.36*hero)*_FloraIris.x;
                    float depth = saturate(.18+.7*radial+.13*sky+.1*_FloraIris.y);
                    float3 pigment = lerp(IrisIndigo,IrisViolet,depth);
                    float3 blush = lerp(pigment,IrisRose,_FloraIris.w*hero*silk*max(fine,.72*wash));
                    float3 glass = (body*penumbra*glaze + silver*silk*wash*.026*glaze)*blush*(1.22+.39*_FloraIris.y);
                    float3 flash = lerp(IrisPearl,IrisIce,saturate(.58+.42*_FloraIris.z));
                    glass += silver*(edgeLight + .18*spine)*flash*(.79+.63*_FloraIris.z);
                    glass += .81*sheen*silver*lerp(IrisViolet,IrisRose,_FloraIris.w*hero);
                    float3 heartLight = lerp(IrisViolet,IrisPearl,1-smoothstep(.12,.83,radial));
                    glass += _EmissionColor.rgb*heartLight*min(3.25,core);
                    rgb = lerp(rgb,min(glass*_FloraBrightness,3.4),tint);
                }
                
                if(_NoirFill.w>.5)
                {
                    float incidence=pow(1-facing,3);
                    float focus=1-smoothstep(5.4,15,abs(i.world.z-52));
                    float crown=pow(saturate(1-radial),2);
                    float3 sideLight=NoirFilm(ray,incidence,.24+.28*rough,_NoirGlass.y);
                    float3 softkey=NoirTint(float3(.55,.76,.81))*
                        (.017+.041*_NoirBand.x)*saturate(dot(n,float3(-.41,.73,-.54))+.28)*silk;
                    float3 blushKey=NoirTint(float3(.97,.90,.79));
                    float hot=(1+_NoirBand.w*.37+_NoirBand.y*.19);
                    rgb*=lerp(1,_NoirGlass.x*(.88+.18*wash),silk);
                    rgb+=_FloraBrightness*(sideLight*(.66+.34*focus)+softkey*_NoirFill.x+
                        blushKey*_NoirGlass.z*crown*focus*(.093+.36*core)*hot);
                    rgb=NoirAir(rgb,i.world.xyz);
                }

        return float4(MixFog(rgb, i.fogCoord), 1.0);
            }
            ENDHLSL
        }
    }
    CustomEditor "FloraSurfaceInspector"
    Fallback Off
}

