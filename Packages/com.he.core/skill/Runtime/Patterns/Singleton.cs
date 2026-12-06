using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Scene-scoped generic Singleton for Unity 6.
    /// Auto-locates an existing instance via <see cref="Object.FindFirstObjectByType{T}()"/>
    /// or lazily creates one when accessed during Play Mode.
    /// </summary>
    public class Singleton<T> : MonoBehaviour where T : Component
    {
        protected static T instance;
        private static bool s_SubscribedToReset;

        public static bool HasInstance => instance != null;

        public static T TryGetInstance() => HasInstance ? instance : null;

        public static T Instance
        {
            get
            {
                EnsureResetHook();

                if (instance == null)
                {
                    instance = FindFirstObjectByType<T>();
                    if (instance == null)
                    {
                        if (CoreLifecycle.IsQuitting)
                        {
                            return null;
                        }

                        var go = new GameObject($"{typeof(T).Name} (Auto-Generated)");
                        instance = go.AddComponent<T>();
                    }
                }

                return instance;
            }
        }

        protected virtual void Awake()
        {
            EnsureResetHook();
            InitializeSingleton();
        }

        protected virtual void InitializeSingleton()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (instance == null)
            {
                instance = this as T;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        protected virtual void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private static void EnsureResetHook()
        {
            if (s_SubscribedToReset)
            {
                return;
            }

            CoreLifecycle.OnSubsystemReset += ResetStaticState;
            s_SubscribedToReset = true;
        }

        private static void ResetStaticState()
        {
            instance = null;
        }
    }
}
