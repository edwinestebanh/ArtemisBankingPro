namespace Application.Interfaces;

public interface IRepository<T> where T : class
{
    Task<List<T>> List(CancellationToken ct = default);
    Task<T?> Get(int id, CancellationToken ct = default);
    Task Add(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
    Task<int> Save(CancellationToken ct = default);
}