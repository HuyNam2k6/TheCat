namespace He.Core.SaveLoad
{
    /// <summary>
    /// Abstraction for converting serializable data objects to and from text payloads.
    /// </summary>
    public interface ISerializer
    {
        string Serialize<T>(T obj);
        T Deserialize<T>(string data);
    }
}
