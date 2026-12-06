namespace He.Core.Pooling
{
    /// <summary>
    /// Optional lifecycle contract for pooled components to reset state cleanly on spawn and return.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawnFromPool();
        void OnReturnToPool();
    }
}
