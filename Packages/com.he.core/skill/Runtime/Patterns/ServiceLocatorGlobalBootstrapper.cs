using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Configures the attached <see cref="ServiceLocator"/> as the Global container.
    /// </summary>
    [AddComponentMenu("He Core/Service Locator Global")]
    public class ServiceLocatorGlobalBootstrapper : ServiceLocatorBootstrapper
    {
        [SerializeField] private bool dontDestroyOnLoad = true;

        protected override void Bootstrap()
        {
            Container.ConfigureAsGlobal(dontDestroyOnLoad);
        }
    }
}
