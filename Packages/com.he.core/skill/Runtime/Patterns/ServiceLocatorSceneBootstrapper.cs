using UnityEngine;

namespace He.Core.Patterns
{
    /// <summary>
    /// Configures the attached <see cref="ServiceLocator"/> as the Scene container.
    /// </summary>
    [AddComponentMenu("He Core/Service Locator Scene")]
    public class ServiceLocatorSceneBootstrapper : ServiceLocatorBootstrapper
    {
        protected override void Bootstrap()
        {
            Container.ConfigureForScene();
        }
    }
}
