using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace He.Core.SaveLoad
{
    /// <summary>
    /// Storage backend abstraction supporting both synchronous and Unity 6 <see cref="Awaitable"/> async I/O.
    /// </summary>
    public interface IDataService
    {
        void Save<T>(string slotName, T data, bool overwrite = true);
        Awaitable SaveAsync<T>(string slotName, T data, bool overwrite = true, CancellationToken cancellationToken = default);
        T Load<T>(string slotName);
        Awaitable<T> LoadAsync<T>(string slotName, CancellationToken cancellationToken = default);
        bool Exists(string slotName);
        void Delete(string slotName);
        void DeleteAll();
        IReadOnlyList<string> ListSaves();
    }
}
