using He.Core.Events;
using UnityEditor;
using UnityEngine;

namespace He.Core.Editor
{
    [CustomEditor(typeof(VoidEventChannelSO))]
    public sealed class VoidEventChannelEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var channel = (VoidEventChannelSO)target;
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Active Listeners", channel.ListenerCount.ToString());

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Raise Event (Play Mode)"))
                {
                    channel.Raise();
                }
            }
        }
    }
}
