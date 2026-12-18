#ifndef FLORA_AUDIO_REACTIVE_INCLUDED
#define FLORA_AUDIO_REACTIVE_INCLUDED

// Published once by AudioAnalyzer. Never shadow these with material properties.
float _AudioLevel, _AudioBass, _AudioMid, _AudioHigh, _AudioBeat;
float4 _AudioBands[2];

float FloraResponse()
{
    return saturate(_ZoneGain*_FloraState.x)*step(.5,_FloraState.w)*step(.5,_FloraState.y);
}

float3 FloraAccent(float radius, float edge)
{
    // Linear RGB from mint, cyan, violet and pink sRGB swatches.
    float3 hue=lerp(float3(0,.624,1),float3(.258,0,1),_AudioMid);
    hue=lerp(float3(0,1,.347),hue,smoothstep(.08,.62,radius));
    float impulse=_AudioBeat*_ZoneTransient*_FloraState.z;
    hue=lerp(hue,float3(1,0,.156),impulse*.75);
    float detail=saturate(edge)*(.32*_AudioLevel+.65*_AudioHigh);
    return hue*FloraResponse()*(detail+.36*(1-radius)*_AudioLevel+.24*impulse);
}
#endif
