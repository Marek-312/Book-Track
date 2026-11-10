
public interface IRepository<T> where T:class
{
    Task SetAsync(string key,T value);
    Task<T?> GetAsync(string key);
    Task<Bool> DeleteAsync(string key);
}