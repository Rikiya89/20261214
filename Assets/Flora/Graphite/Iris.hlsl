#ifndef FLORA_IRIS_INCLUDED
#define FLORA_IRIS_INCLUDED
// Outside the gallery camera this uniform is zero: exact silver rendering.
// X: colour wet mix. Y: bass breath. Z: air. W: isolated kick envelope.
float4 _FloraIris;
// World-Z of the travelling wall head, wall energy, delayed fan energy, age.
float4 _FloraTransit;
// Linear response: petrol, blue steel, ice, then a short warm silver kick.
static const float3 IrisInk = float3(.00243,.00439,.0056);
static const float3 IrisIndigo = float3(.074,.221,.267);
static const float3 IrisViolet = float3(.22,.49,.60);
static const float3 IrisIce = float3(.58,.84,.91);
static const float3 IrisRose = float3(1.12,.91,.71);
static const float3 IrisPearl = float3(.97,.94,.88);
#endif
