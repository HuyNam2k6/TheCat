using He.Core.Audio;
using He.Core.Events;
using He.Core.Patterns;
using He.Core.Pooling;
using He.Core.Timers;
using UnityEditor;
using UnityEngine;

namespace He.Core.Editor
{
    /// <summary>
    /// Editor menu shortcuts and Play Mode cleanup hooks for He Core Framework.
    /// </summary>
    [InitializeOnLoad]
    public static class HeCoreMenuTools
    {
        static HeCoreMenuTools()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EventBusRegistry.ClearAllBuses();
            }
        }

        [MenuItem("GameObject/He Core/Service Locator (Global)", false, 10)]
        private static void CreateGlobalServiceLocator(MenuCommand command)
        {
            CreateCoreObject("ServiceLocator [Global]", command, typeof(ServiceLocator), typeof(ServiceLocatorGlobalBootstrapper));
        }

        [MenuItem("GameObject/He Core/Service Locator (Scene)", false, 11)]
        private static void CreateSceneServiceLocator(MenuCommand command)
        {
            CreateCoreObject("ServiceLocator [Scene]", command, typeof(ServiceLocator), typeof(ServiceLocatorSceneBootstrapper));
        }

        [MenuItem("GameObject/He Core/Audio Manager", false, 12)]
        private static void CreateAudioManager(MenuCommand command)
        {
            CreateCoreObject("AudioManager", command, typeof(AudioManager));
        }

        [MenuItem("GameObject/He Core/Prefab Pool Manager", false, 13)]
        private static void CreatePrefabPoolManager(MenuCommand command)
        {
            CreateCoreObject("PrefabPoolManager", command, typeof(PrefabPoolManager));
        }

        [MenuItem("Tools/He Core/Diagnostics/Log Active Core Stats")]
        private static void LogCoreStats()
        {
            Debug.Log(
                $"[He.Core Stats] Global ServiceLocator: {(ServiceLocator.HasGlobal ? "Active" : "None")} | " +
                $"EventBuses Registered: {EventBusRegistry.ActiveBusCount} | " +
                $"Active Timers: {TimerManager.ActiveTimerCount} | " +
                $"AudioManager: {(AudioManager.HasInstance ? "Active" : "None")}");
        }

        [MenuItem("Tools/He Core/Diagnostics/Clear All Event Buses")]
        private static void ClearAllEventBuses()
        {
            EventBusRegistry.ClearAllBuses();
            Debug.Log("[He.Core] Cleared all active EventBus<T> bindings.");
        }

        private static void CreateCoreObject(string objectName, MenuCommand command, params System.Type[] components)
        {
            var go = new GameObject(objectName, components);
            GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
            Undo.RegisterCreatedObjectUndo(go, $"Create {objectName}");
            Selection.activeObject = go;
        }
    }
}
