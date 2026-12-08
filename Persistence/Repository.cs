using Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Persistence;

public class Repository<T>(BankDb db) : IRepository<T> where T : class
{
    public Task<List<T>> List(CancellationToken ct = default) => db.Set<T>().ToListAsync(ct);
    public async Task<T?> Get(int id, CancellationToken ct = default) => await db.Set<T>().FindAsync(new object[] { id }, ct);
    public async Task Add(T entity, CancellationToken ct = default) => await db.Set<T>().AddAsync(entity, ct);
    public void Update(T entity) => db.Set<T>().Update(entity);
    public void Remove(T entity) => db.Set<T>().Remove(entity);
    public Task<int> Save(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}