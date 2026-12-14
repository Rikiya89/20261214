Shader "Flora/Environment"
{
    Properties
    {
        [Enum(Botanical,0,Ring,1,Floor,2,Particle,3,Seed,4)] _Mode("Surface mode", Float) = 0
        _BaseColor("Base", Color) = (.2,.2,.2,1)
        _EdgeColor("Edge", Color) = (.667,.667,.667,1)
        [HDR] _EmissionColor("Emission colour", Color) = (1,1,1,1)
        _Emission("Emission", Range(0,2)) = .64
        _Opacity("Opacity", Range(0,1)) = .86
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
        [HideInInspector] _ZWrite("Depth write", Float)=0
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
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite [_ZWrite]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex FloraVert
            #pragma fragment FloraFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "../Core/FloraSurface.hlsl"
            ENDHLSL
        }
    }
    CustomEditor "FloraSurfaceInspector"
    Fallback Off
}
