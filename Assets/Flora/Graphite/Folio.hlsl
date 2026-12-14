#ifndef FLORA_FOLIO
#define FLORA_FOLIO
// The gallery camera provides the measured finish and the slow musical envelopes.
// X: finish enabled, Y: sustained crest, Z: upper harmonics, W: phrase weight.
float4 _FloraFinish;
TEXTURE2D(_FloraSlateAlbedo); SAMPLER(sampler_FloraSlateAlbedo);
TEXTURE2D(_FloraSlateRough);  SAMPLER(sampler_FloraSlateRough);
TEXTURE2D(_FloraSlateNormal); SAMPLER(sampler_FloraSlateNormal);
TEXTURE2D(_FloraSteelRough);  SAMPLER(sampler_FloraSteelRough);
TEXTURE2D(_FloraSteelNormal); SAMPLER(sampler_FloraSteelNormal);

float2 panelKey(float2 panel)
{
    float3 h=frac(panel.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.xx+h.yz)*h.zy);
}

// UV derivatives are taken before the per-slab offset so adjacent panels
// do not pull in a black mip seam. World units survive nonuniform scaling.
struct Finish
{
    float albedo, rough, gloss, jointAO;
    float3 n;
    float2 detail;
    float steel;
};

Finish ReadFinish(float3 p,float3 geo,float2 plane,float2 uv,float3 sampleNormal,
    float tone,float macro,float baseRough,float amplitude,float surface)
{
    Finish a=(Finish)0;
    float3 axis=abs(geo);
    float3 tangent=axis.x>.6 ? float3(0,0,1) : float3(1,0,0);
    float3 bitangent=axis.y>.6 ? float3(0,0,1) : float3(0,1,0);
    float2 detail=sampleNormal.xy*amplitude;
    a.albedo=clamp(.40+.98*tone+.44*macro+dot(detail,float2(1.35,1.75)),.32,1.55);
    a.gloss=clamp(1.65-baseRough+dot(detail,float2(-2.4,2.8)),.08,1.8);
    a.jointAO=1; a.rough=baseRough; a.n=geo; a.detail=detail;
    if (_FloraFinish.x<=0) return a;
    bool deck=surface<.5;
    // The thin standing joints and skirting are separate meshes, not a
    // highlight drawn over every wall. Distinguish by object pivot, not pixels.
    float3 pivot=TransformObjectToWorld(float3(0,0,0));
    bool metal=(surface>.5&&surface<1.5) || (surface>2.5 && abs(pivot.x)>9.61);
    float2 cuts=deck ? (plane+float2(1.72,-34))/float2(3.44,2.55) :
        plane/float2(surface<2.5?4:2.5,3.5);
    float2 key=panelKey(floor(cuts)+float2(geo.x*17,geo.z*11));
    float2 ticks=max(fwidth(cuts),.00005);
    float2 uvx=ddx(uv),uvy=ddy(uv);
    if (deck)
    {
        // Broad slate slabs book-matched across the runner, under a satin sealer.
        float2 flip=step(.5,key)*2-1;
        float2 st=uv*flip+key;
        float3 stone=SAMPLE_TEXTURE2D_GRAD(_FloraSlateAlbedo,sampler_FloraSlateAlbedo,st,uvx*flip,uvy*flip).rgb;
        float porosity=SAMPLE_TEXTURE2D_GRAD(_FloraSlateRough,sampler_FloraSlateRough,st,uvx*flip,uvy*flip).r;
        detail=UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_FloraSlateNormal,sampler_FloraSlateNormal,st,uvx*flip,uvy*flip)).xy*flip;
        float fleck=dot(stone,float3(.2126,.7152,.0722));
        a.albedo=clamp((.57+fleck*19+.36*macro+.15*key.x)*(1-.44*porosity),.48,1.7);
        a.rough=clamp(.285+.59*porosity+.07*key.y,.25,.88);
        a.gloss=clamp((1.23-a.rough)*1.4+.36*(macro-.29),.13,1.42);
        detail*=amplitude*.53;
    }
    else if (metal)
    {
        float2 brush=plane.yx*float2(.48,1.42);
        float tooth=SAMPLE_TEXTURE2D(_FloraSteelRough,sampler_FloraSteelRough,brush).r;
        detail=UnpackNormal(SAMPLE_TEXTURE2D(_FloraSteelNormal,sampler_FloraSteelNormal,brush)).yx*.92*amplitude;
        a.rough=clamp(.21+.47*tooth,.21,.71);
        a.albedo=.56+.56*tooth;
        a.gloss=clamp(1.23-tooth,.21,1.23);a.steel=1;
    }
    else
    {
        float2 st=uv+key;
        float grout=SAMPLE_TEXTURE2D_GRAD(_Stone,sampler_Stone,st,uvx,uvy).g;
        float grain=SAMPLE_TEXTURE2D_GRAD(_Matte,sampler_Matte,st,uvx,uvy).r;
        float2 pores=UnpackNormal(SAMPLE_TEXTURE2D_GRAD(_Grain,sampler_Grain,st,uvx,uvy)).xy;
        float2 g=frac(cuts)-.5;
        float2 border=(.5-abs(g))*float2(surface<2.5?4:2.5,3.5);
        float d=min(border.x,border.y);
        float arris=1-smoothstep(.003,.024,d);
        float2 scale=float2(4,3.5);
        float hole=length((abs(g)-float2(.356,.35))*scale);
        float aa=max(.001,max(ticks.x,ticks.y)*3.5);
        float rim=(1-smoothstep(.022,.026+aa,hole))*(1-smoothstep(.024,.09,aa))*step(1.5,surface)*(1-step(2.5,surface));
        float bore=1-smoothstep(.012,.017+aa,hole);
        a.jointAO=(1-.21*arris)*(1+rim*(.26-.99*bore));
        a.albedo=clamp((.39+1.04*grout+.38*macro+.24*key.y)*(.91+.34*tone),.39,1.54);
        detail=(pores*.74+sampleNormal.xy*.25)*amplitude;
        a.rough=clamp(.55+.34*grain+.11*key.x,.52,.97);
        a.gloss=.07+.11*(1-grain);
    }
    a.detail=detail;
    a.n=SafeNormalize(geo+detail.x*tangent+detail.y*bitangent);
    return a;
}

// A rough, view-dependent approximation of the luminous portal in the deck.
// Its projected width grows with distance and microfacet roughness. No capture
// camera, screen-space readback, or fake duplicate flower is involved.
float PortalEcho(float3 p,float3 eye,Finish a)
{
    float3 ray=reflect(-eye,a.n);
    float approach=(52.2-p.z)/max(.025,ray.z);
    float2 aperture=p.xy+ray.xy*approach-float2(0,7.26);
    float radius=length(aperture);
    float blur=.24+.039*max(0,approach)+1.22*a.rough*a.rough;
    float rim=bell((radius-5.27)/blur);
    float core=bell(radius/4.6);
    float fresnel=.046+.93*pow(1-saturate(dot(eye,a.n)),5);
    float visible=smoothstep(.1,.5,ray.z)*smoothstep(.3,2,approach)*(1-smoothstep(16,27,approach));
    return visible*fresnel*a.gloss*(.29*rim+.36*core)*(.76+.44*_FloraFinish.y);
}

// Directional grazing streaks on burnished vertical reveals, modulated
// by the brushed roughness texture instead of brightening the base colour.
float Polish(float3 p,float3 eye,Finish a)
{
    float3 reflected=reflect(-eye,a.n);
    float incidence=abs(dot(a.n,eye));
    float strip=bell((reflected.y-.38)/(.11+.2*a.rough));
    float bevel=bell((reflected.y+.1)/(.023+.12*a.rough));
    float f=.26+.74*pow(1-incidence,4);
    return (.035+.27*strip+.16*bevel)*f*a.gloss*(.75+.52*_FloraFinish.z);
}
#endif
