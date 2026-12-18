Shader "Flora/Graphite Relief"
{
  Properties
  {
    _BaseColor("Graphite tone",Color)=(.11,.11,.11,1)
    [NoScaleOffset] _Stone("Concrete 034 / Colour",2D)="white"{}
    [NoScaleOffset] [Normal] _Grain("Normal GL",2D)="bump"{}
    [NoScaleOffset] _Matte("Roughness",2D)="gray"{}
    _Metres("Map size (metres)",Range(1,8))=3.8
    _Relief("Grain relief",Range(0,2))=1
    _Wash("Grazing light",Range(0,2))=1
    _Sheen("Honed reflection",Range(0,2))=.74
    [Enum(Deck,0,Arcade,1,Gallery,2,Recess,3,Stone,4)] _Surface("Architectural finish",Float)=0
    _ZoneGain("Zone response",Range(0,1))=.35
    [Toggle] _ZoneTransient("Percussion and shockwaves",Float)=1
    _Wave("Ring wash", Range(0,1))=.65
    _Emission("Reactive light",Range(0,2))=.8
    // Shared FloraVert inputs. The floor stays flat.
    [HideInInspector] _Displace("Displacement",Float)=0
    [HideInInspector] _Motion("Motion",Float)=0
    [HideInInspector] _Phase("Phase",Float)=0
    [HideInInspector] _Opacity("Opacity",Float)=1
    [HideInInspector] _FloraLocalPlayerPos("Observer",Vector)=(0,0,0,0)
    [HideInInspector] _Mode("Floor",Float)=2
    [HideInInspector] _FloraBus("Audio bus",2D)="black"{}
    [HideInInspector] _FloraState("Intensity Motion Wave Quality",Vector)=(1,1,1,1)
    [HideInInspector] _FloraBrightness("Brightness",Float)=1
    [HideInInspector] _FloraSpeed("Animation speed",Float)=1
    [HideInInspector] _Route0("Route 1",Vector)=(1,9,.68,0)
    [HideInInspector] _Limit0("Limit 1",Vector)=(0,1,1,0)
    [HideInInspector] _Route1("Route 2",Vector)=(3,6,.4,0)
    [HideInInspector] _Limit1("Limit 2",Vector)=(0,1,1,0)
    [HideInInspector] _Route2("Route 3",Vector)=(6,9,.22,0)
    [HideInInspector] _Limit2("Limit 3",Vector)=(0,1,1,0)
    [HideInInspector] _Route3("Route 4",Vector)=(7,14,.36,0)
    [HideInInspector] _Limit3("Limit 4",Vector)=(0,1,1,0)
  }
  SubShader
  {
    Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
    Pass
    {
      Tags {"LightMode"="UniversalForwardOnly"}
      HLSLPROGRAM
      #pragma target 4.0
      #pragma multi_compile_instancing
      #pragma multi_compile_fog
      #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
      #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
      #pragma vertex FloraVert
      #pragma fragment Relief
      // Share the gallery's 12-channel bus, four routes and stereo-aware floor vertex path.
      #include "Iris.hlsl"
        #include "../Shaders/Core/FloraSurface.hlsl"
      #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
      #include "Noir/Noir.hlsl"

      float GalleryLights(FloraOut i)
      {
        float energy=0;
        #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP || defined(_ADDITIONAL_LIGHTS_VERTEX)
          InputData inputData=(InputData)0;
          inputData.positionWS=i.world.xyz;
          inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
          uint count=GetAdditionalLightsCount();
          LIGHT_LOOP_BEGIN(count)
              Light lamp=GetAdditionalLight(lightIndex,inputData.positionWS);
              float lambert=saturate(dot(normalize(i.nrm.xyz),lamp.direction));
              energy+=dot(lamp.color,float3(.2126,.7152,.0722))*lamp.distanceAttenuation*lambert;
          LIGHT_LOOP_END
        #endif
        return .245*energy/(1+.8*energy);
      }
      TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
      TEXTURE2D(_Matte); SAMPLER(sampler_Matte);
      TEXTURE2D(_Grain); SAMPLER(sampler_Grain);

      float bell(float d) { return exp2(-d*d); }
      #include "Folio.hlsl"
      // A cut joint with one polished lip. Suppress the whole joint below pixel scale.
      float joint(float x)
      {
        float d=frac(x+.5)-.5;
        float aa=max(fwidth(x),.0001);
        float cut=1-smoothstep(.001,.002+aa,abs(d));
        float lip=1-smoothstep(.0006,.0012+aa,abs(d-.004));
        return 1+(.23*lip-.53*cut)*(1-smoothstep(.002,.014,aa));
      }
      float4 Relief(FloraOut i):SV_Target
      {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        float3 p=i.world.xyz;
        float3 axis=abs(i.nrm.xyz);
        float2 plane=axis.y>.6?p.xz:(axis.x>.6?p.zy:p.xy);
        float2 uv=plane/max(_Metres,.1);
        float3 color=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,uv).rgb;
        float tone=dot(color,float3(.2126,.7152,.0722));
        float macro=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,float2(-uv.y,uv.x)*.38+.25).g;
        float rough=SAMPLE_TEXTURE2D(_Matte,sampler_Matte,uv).r;
        float3 grainN=UnpackNormal(SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv));
        float3 flatN=SafeNormalize(i.nrm.xyz);
        Finish finish=ReadFinish(p,flatN,plane,uv,grainN,tone,macro,rough,_Relief,_Surface);
        float2 grain=finish.detail;
        float body=finish.albedo*finish.jointAO;
        float shine=finish.gloss;
        float3 viewer=GetWorldSpaceNormalizeViewDir(p);
        i.nrm.xyz=finish.n;
        float envelope=1+_Emission*saturate(i.data.y)*_FloraState.y;
        float wash=0, spec=0, cuts=1;
        if(_Surface<.5)
        {
          // Slabs sit below the existing kick ribbon. A soft, view-dependent disc
          // echo uses the reflection vector, not a duplicate camera or SSR pass.
          float2 at=p.xz-float2(0,52);
          float d=length(at);
          float ring=bell((d-6.95)/.44);
          float approach=bell((p.z-33)/3.6);
          float run=abs(p.x);
          float lane=bell(p.x/1.58);
          float pool=bell(d/6.55);
          wash=.006*lane+.007*pool+.003*bell((run-1.72)/.26);
          wash+=.043*approach*bell((run-2.17)/.43);
          wash+=.009*ring*_Wave*(1+i.nrm.w+i.world.w);
          float3 eye=GetWorldSpaceNormalizeViewDir(p);
          float3 ray=reflect(-eye,normalize(float3(grain.x*.36,1,grain.y*.36)));
          float3 to=float3(-p.x,7.4,52-p.z);
          float alignment=saturate(dot(ray,normalize(to)));
          spec=(.029*pow(alignment,16)+.041*pow(alignment,97))*bell(d/12);
          spec+=.018*pool*bell(p.x/1.65)+.01*ring;
          cuts=joint((p.x+1.72)/3.44)*joint((p.z-34)/2.55);
        }
        else if(_Surface<1.5)
        {
          float y=max(p.y,0);
          wash=.053*exp2(-y*2.4)+.017*bell((p.z-35.45)/.89)+.008*bell((p.z-30.5)/.89);
          spec=.026*bell((y-.12)/.16);
          cuts=joint((p.z-30.2)/1.4);
        }
        else if(_Surface<2.5)
        {
          float u=frac((p.z-36)/4)-.5;
          wash=.012*bell((p.y-4.8)/5.2)+.041*bell(u/.27)*exp2(-max(0,p.y)*.43);
          wash+=.010*bell((p.y-18.4)/4.9)*bell(u/.33);
          cuts=joint((p.z-36)/4)*joint(p.y/3.5);
        }
        else if(_Surface<3.5)
        {
          wash=.004*bell((p.y-1.4)/2.8)+.007*bell((abs(p.x)-13.8)/1.92);
          cuts=joint(p.x/2.5)*joint(p.y/3.5);
        }
        else wash=.009+.012*axis.y;
        float glint=0;
        if(_FloraFinish.x>0)
        {
          if(_Surface<.5)
          {
            spec*=.41;
            glint=PortalEcho(p,viewer,finish)*_Sheen;
          }
          else if(finish.steel>.5)
          {
            glint=Polish(p,viewer,finish);
            cuts=1;
          }
          else
          {
            // The face catches the oblique gallery key; clamp crevice shading
            // rather than painting white or black streaks into the normal map.
            float3 keyLight=SafeNormalize(float3(-.33*sign(p.x),.64,.73));
            float grazing=dot(finish.n-flatN,keyLight);
            body*=clamp(1+2.05*grazing,.58,1.38);
            glint=.0018*(1-finish.rough);
          }
        }
        float3 rgb=(_BaseColor.rgb+_Wash*(wash*envelope+GalleryLights(i)))*body+spec*_Sheen*shine*envelope;
        rgb+=glint;
        // Let the upper masonry dissolve into the black chamber, not a hard skyline.
        float shade=1-smoothstep(10,22.8,p.y);
        float fade=(_Surface>1.5 && _Surface<3.5) ? shade : 1;
        float3 lit=MixFog(rgb*cuts*_FloraBrightness,i.fogCoord);
        float3 old = lerp(float3(.00182,.00182,.00182),lit,fade);
        // Low blue bounce between the piers. Preserve aggregate grain and the original light pools.
        float room=bell((p.z-51)/9.5);
        float3 stone=lerp(float3(.41,.55,.59),float3(.27,.40,.47),room);
        float3 blue=rgb*stone;
        blue+=room*(spec*_Sheen*shine+.002*wash)*IrisViolet*(.86+.64*_FloraIris.y);
        blue+=.48*IrisInk;
        blue+=glint*(_Surface<.5 ? (.56*IrisViolet+.16*IrisIce) : .54*IrisPearl);
        float3 night=lerp(IrisInk,MixFog(blue*cuts*_FloraBrightness,i.fogCoord),fade);
        float3 result=lerp(old,night,_FloraIris.x);
        // A reflected score on the existing stone, not another light or post effect.
        // The wall wash rises as it nears the walker. A thin lip continues into the deck.
        if (_FloraTransit.y>0 && (_Surface<.5 || (_Surface>1.5 && _Surface<2.5)))
        {
            float roomEdge=abs(abs(p.x)-16.91);
            float height=.82+2.7*_FloraTransit.w;
            float depth=p.z-_FloraTransit.x-(p.x<0 ? .39 : -.39);
            float lift=_Surface<.5 ? -height-roomEdge : p.y-height;
            float path=depth-.3*lift;
            float head=bell(path/1.23);
            float bed=bell(path/2.85);
            float pool=bell(lift/1.14)*head;
            float gleam=bell((lift-.32*sin(depth*1.34))/.052)*bell(depth/2.45);
            float skirt=bell((lift+height-.08)/.24)*bed;
            float upward=bell((lift-1.55)/2.85)*bell((path-.65)/.73);
            float gain=_FloraTransit.y*cuts*body*_FloraBrightness*fade;
            float3 light=IrisIce*(.21*pool+.57*gleam+.12*skirt)+IrisViolet*(.057*upward+.068*bed*bell(lift/2.8));
            if(_Surface<.5) light+=IrisIce*.078*bell(roomEdge/1.55)*head;
            result+=gain*lerp(dot(light,float3(.21,.72,.07)).xxx,light,_FloraIris.x);
        }
        
        if(_NoirFill.w>.5)
        {
            if(_Surface<.5)
            {
                // Ground the two curved terraced wings and the forecourt pair.
                float2 delta=max(abs(float2(abs(p.x)-8.214,p.z-51.64))-float2(4.7,1.88),0);
                float d=length(delta);
                float stem=length(float2(abs(p.x)-4.1,p.z-45.1));
                float shadow=.54*bell(d/.28)+.26*bell(d/1.22)+.64*bell(stem/.42);
                result*=1-_NoirMix.z*saturate(shadow);
                float3 bounced=reflect(-viewer,finish.n);
                float fr=pow(1-saturate(dot(finish.n,viewer)),4);
                float3 spread=NoirRef(bounced,.56+.4*finish.rough);
                float trace=bell((p.z-48)/8.1);
                result+=spread*fr*.108*trace*finish.gloss*_FloraBrightness;
                float lateral=bell((abs(p.x)-5.7)/2.46)*bell((p.z-46)/4.2);
                result+=NoirTint(float3(.005,.008,.009))*lateral*body*_NoirFill.y*_FloraBrightness;
            }
            result=NoirAir(result,p);
        }

        return float4(result,1);
      }
      ENDHLSL
    }
  }
  CustomEditor "FloraSurfaceInspector"
  Fallback Off
}

