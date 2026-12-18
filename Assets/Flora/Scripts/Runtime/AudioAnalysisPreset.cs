using UnityEngine;

[CreateAssetMenu(menuName="FLORA/Audio Analysis Preset")]
public sealed class AudioAnalysisPreset : ScriptableObject
{
    [Header("RMS and eight logarithmic bands")]
    [Range(0,.05f)] public float silenceFloor=.001f;
    [Min(.001f)] public float peakFloor=.06f;
    [Min(.01f)] public float peakRelease=3f;
    [Min(.001f)] public float attack=.025f;
    [Min(.001f)] public float release=.18f;

    [Header("Spectral flux")]
    [Min(.01f)] public float historySeconds=.5f;
    [Min(0)] public float deviations=1.5f;
    [Min(.0001f)] public float fluxFloor=.015f;
    [Min(.01f)] public float cooldown=.16f;
    [Min(.01f)] public float decay=.14f;
}
