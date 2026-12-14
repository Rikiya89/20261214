using UnityEditor;
using UnityEngine;
[CustomEditor(typeof(FloraChannelProfile))]
public sealed class FloraChannelProfileInspector : Editor
{
    readonly bool[] expanded = new bool[12];

    public override bool RequiresConstantRepaint() => Application.isPlaying;
    public override void OnInspectorGUI()
    {
        var profile=(FloraChannelProfile)target;
        if(profile.channels==null || profile.channels.Length!=12){profile.Defaults();EditorUtility.SetDirty(profile);}
        var manager=Application.isPlaying ? Object.FindAnyObjectByType<FloraAudioManager>() : null;
        if(manager && manager.profile==profile)
        {
            for(int i=0;i<12;i++)
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false,15),manager.levels[i],FloraChannelProfile.Labels[i]+"  "+manager.levels[i].ToString("F3"));
        }
        EditorGUILayout.HelpBox("Live meters in Play Mode. Kick, snare, hi-hat and beat are estimated onsets, not separated stems.",MessageType.Info);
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

        if(changed)EditorUtility.SetDirty(profile);
    }
}
