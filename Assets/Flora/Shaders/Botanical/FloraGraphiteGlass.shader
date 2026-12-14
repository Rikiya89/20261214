Shader "Flora/GraphiteGlass"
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
            #include "../Core/FloraSurface.hlsl"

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
                float3 rgb = min(body + silver * edgeLight, .98);

                // Values above unity are reserved for materials explicitly designated
                // as the core. Upper-band activity moves the glint, not the body.
                float heart = 1.0 - smoothstep(.08, .74, radial);
                float coreGain = max(0.0, _Emission - 1.0);
                float coreMask = saturate(.13 + .93 * max(lip, rim) + .26 * softbox + .16 * vein);
                float core = heart * coreMask * (2.38 + .55 * energy + .38 * pulse) * coreGain;
                rgb = min(rgb * _FloraBrightness, .99) + _EmissionColor.rgb * min(3.25, core * _FloraBrightness);
                return float4(MixFog(rgb, i.fogCoord), 1.0);
            }
            ENDHLSL
        }
    }
    CustomEditor "FloraSurfaceInspector"
    Fallback Off
}
