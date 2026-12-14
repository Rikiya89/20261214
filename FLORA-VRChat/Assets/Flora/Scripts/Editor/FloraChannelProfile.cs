#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class FloraChannelProfile : ScriptableObject
{
    [System.Serializable] public sealed class Channel
    {
        public bool enabled = true;
        [Range(0,24)] public float gain = 5f;
        [Range(0,4)] public float sensitivity = 1f;
        [Range(0,0.95f)] public float threshold = .022f;
        [Range(0,3)] public float responseIntensity = 1f;
        [Range(.001f,1)] public float attackSeconds = .045f;
        [Range(.001f,2)] public float releaseSeconds = .19f;
        [Range(0,1)] public float smoothingSeconds = .04f;
        [Range(0,1)] public float minimum = 0f;
        [Range(0,1)] public float maximum = 1f;
        [Range(.1f,4)] public float responseExponent = .86f;
        public bool invert;
        [Range(14,11800)] public float fromHz = 20;
        [Range(14,11800)] public float toHz = 60;
        [Range(.01f,1)] public float cooldownSeconds = .165f;
        [Range(.01f,1)] public float decaySeconds = .115f;
    }
    public static readonly string[] Labels = { "Sub Bass","Bass","Low Mid","Mid","High Mid","High","Treble","Kick","Snare","Hi-Hat","Volume","Beat" };
    public Channel[] channels;
    [HideInInspector] public Texture2D parameters;
    [HideInInspector] public CustomRenderTexture envelope;
    public void Defaults()
    {
        float[] low  = { 20,60,250,500,2000,4000,8000,40,250,5100,0,0 };
        float[] high = { 60,250,500,2000,4000,8000,11800,155,2200,11000,0,0 };
        channels = new Channel[12];
        for (int i = 0; i < 12; i++)
        {
            var c = channels[i] = new Channel();
            c.fromHz = low[i]; c.toHz = high[i];
            if (i >= 7 && i != 10)
            {
                c.attackSeconds = .008f; c.releaseSeconds = .035f; c.threshold = .07f;
                c.smoothingSeconds = .013f; c.cooldownSeconds = i == 9 ? .065f : .165f;
            }
            if (i >= 10) c.gain = 1.65f;
        }
    }
    public void Bake()
    {
        if (!parameters || channels == null || channels.Length != 12) return;
        var data = new Color[48];
        for (int i=0; i<12; ++i)
        {
            var c = channels[i];
            data[i] = new Color(c.gain,c.sensitivity,c.threshold,c.responseIntensity);
            data[12+i] = new Color(c.attackSeconds,c.releaseSeconds,c.smoothingSeconds,c.minimum);
            data[24+i] = new Color(Mathf.Max(c.minimum,c.maximum),c.responseExponent,
                Mathf.Clamp(c.fromHz,14,11800),Mathf.Clamp(Mathf.Max(c.fromHz,c.toHz),14,11800));
            data[36+i] = new Color(c.enabled?1:0,c.invert?1:0,c.cooldownSeconds,c.decaySeconds);
        }
        parameters.SetPixels(data); parameters.Apply(false,false); EditorUtility.SetDirty(parameters);
        EditorUtility.SetDirty(this);
    }
}

[CustomEditor(typeof(FloraChannelProfile))]
public sealed class FloraChannelProfileInspector : Editor
{
    readonly bool[] expanded = new bool[12];
    Material meter;
    void OnDisable() { if (meter) DestroyImmediate(meter); }
    public override bool RequiresConstantRepaint() { return Application.isPlaying; }
    public override void OnInspectorGUI()
    {
        var profile=(FloraChannelProfile)target;
        if (profile.channels==null || profile.channels.Length!=12) { profile.Defaults(); profile.Bake(); }
        if (profile.envelope)
        {
            if (!meter)
            {
                var shader = Shader.Find("Hidden/Flora/Meter");
                if (shader) meter = new Material(shader) {hideFlags = HideFlags.HideAndDontSave};
            }
            if (meter) EditorGUI.DrawPreviewTexture(GUILayoutUtility.GetRect(10,76,GUILayout.ExpandWidth(true)),profile.envelope,meter,ScaleMode.StretchToFill);
            EditorGUILayout.HelpBox("Meters 01–12 run left to right in Play Mode. Frequency bands are estimates. Kick, snare, hi-hat and beat are onsets, not separated instruments.",MessageType.Info);
        }
        serializedObject.Update();
        var entries=serializedObject.FindProperty("channels");
        EditorGUI.BeginChangeCheck();
        for (int i=0;i<12;++i)
        {
            var c=entries.GetArrayElementAtIndex(i);
            expanded[i]=EditorGUILayout.Foldout(expanded[i],(i+1).ToString("00")+"  /  "+FloraChannelProfile.Labels[i],true);
            if (!expanded[i]) continue;
            ++EditorGUI.indentLevel;
            foreach (string field in new [] {"enabled","gain","sensitivity","threshold","attackSeconds","releaseSeconds","smoothingSeconds","minimum","maximum","responseIntensity","responseExponent","invert"})
                EditorGUILayout.PropertyField(c.FindPropertyRelative(field));
            if (i<10)
            {
                EditorGUILayout.PropertyField(c.FindPropertyRelative("fromHz"));
                EditorGUILayout.PropertyField(c.FindPropertyRelative("toHz"));
            }
            if (i>=7 && i!=10)
            {
                EditorGUILayout.PropertyField(c.FindPropertyRelative("cooldownSeconds"));
                EditorGUILayout.PropertyField(c.FindPropertyRelative("decaySeconds"));
            }
            --EditorGUI.indentLevel;
        }
        bool changed=EditorGUI.EndChangeCheck(); serializedObject.ApplyModifiedProperties();
        if (changed || GUILayout.Button("Bake channel controls")) profile.Bake();
    }
}
#endif
