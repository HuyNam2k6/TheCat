using System;
using System.Collections.Generic;
using System.Reflection;
using He.Core.Attributes;
using UnityEditor;
using UnityEngine;

namespace He.Core.Editor
{
    /// <summary>
    /// Universal custom inspector that renders clickable buttons for parameterless methods
    /// decorated with <see cref="InspectorButtonAttribute"/>. Caches reflection metadata per Type.
    /// </summary>
    [CanEditMultipleObjects]
    [CustomEditor(typeof(UnityEngine.Object), true)]
    public class InspectorButtonEditor : UnityEditor.Editor
    {
        private readonly struct CachedButtonMethod
        {
            public readonly MethodInfo Method;
            public readonly string Label;
            public readonly bool PlayModeOnly;

            public CachedButtonMethod(MethodInfo method, string label, bool playModeOnly)
            {
                Method = method;
                Label = label;
                PlayModeOnly = playModeOnly;
            }
        }

        private static readonly Dictionary<Type, CachedButtonMethod[]> s_MethodCache = new(64);

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (target == null)
            {
                return;
            }

            CachedButtonMethod[] buttons = GetButtons(target.GetType());
            if (buttons.Length == 0)
            {
                return;
            }

            EditorGUILayout.Space(6f);

            for (int i = 0; i < buttons.Length; i++)
            {
                CachedButtonMethod btn = buttons[i];
                bool disabled = btn.PlayModeOnly && !Application.isPlaying;

                using (new EditorGUI.DisabledScope(disabled))
                {
                    if (GUILayout.Button(btn.Label))
                    {
                        for (int t = 0; t < targets.Length; t++)
                        {
                            Undo.RecordObject(targets[t], btn.Label);
                            btn.Method.Invoke(targets[t], null);
                            EditorUtility.SetDirty(targets[t]);
                        }
                    }
                }
            }
        }

        private static CachedButtonMethod[] GetButtons(Type targetType)
        {
            if (s_MethodCache.TryGetValue(targetType, out CachedButtonMethod[] cached))
            {
                return cached;
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo[] methods = targetType.GetMethods(flags);
            List<CachedButtonMethod> list = null;

            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];
                var attr = method.GetCustomAttribute<InspectorButtonAttribute>(true);
                if (attr == null || method.GetParameters().Length != 0)
                {
                    continue;
                }

                list ??= new List<CachedButtonMethod>(4);
                string label = string.IsNullOrWhiteSpace(attr.Label)
                    ? ObjectNames.NicifyVariableName(method.Name)
                    : attr.Label;
                list.Add(new CachedButtonMethod(method, label, attr.PlayModeOnly));
            }

            CachedButtonMethod[] result = list != null ? list.ToArray() : Array.Empty<CachedButtonMethod>();
            s_MethodCache[targetType] = result;
            return result;
        }
    }
}
