using AuthAPI.DataSource;
using AuthAPI.Entities;
using AuthAPI.Exceptions;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace AuthAPI.Repositories
{
    public abstract class BaseRepository<T>(AppDbContext context) where T : class, IEntity
    {
        protected readonly AppDbContext Context = context;
        protected readonly DbSet<T> DbSet = context.Set<T>();

        //Read
        protected ValueTask<T?> GetByIdAsyncTracked(int id, CancellationToken ct = default) =>
            DbSet.FindAsync([id], ct);
        protected Task<T?> FindOneAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
            DbSet.AsNoTracking().FirstOrDefaultAsync(predicate, ct);

        protected Task<List<T>> FindManyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
            DbSet.AsNoTracking().Where(predicate).ToListAsync(ct);


        protected Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default) =>
            DbSet.CountAsync(predicate, ct);

        protected Task<bool> ExistsAsync(
            Expression<Func<T, bool>> predicate,
            CancellationToken ct = default) =>
            DbSet.AnyAsync(predicate, ct);

        //  protected async Task<TResult?> GetPropertyAsync<TResult>(
        //      Expression<Func<T, TResult>> selector,
        //      Expression<Func<T, bool>> predicate,
        //CancellationToken ct = default)
        //  {
        //      return await DbSet
        //          .Where(predicate)
        //          .Select(selector)
        //          .FirstOrDefaultAsync(ct);
        //  }

        //Write
        public async Task UpdateAsync(T entity, CancellationToken ct = default)
        {
            // For tracked entities EF detects changes automatically — Update() only needed if detached
            if (Context.Entry(entity).State == EntityState.Detached)
                DbSet.Update(entity);

            await Context.SaveChangesAsync(ct);
        }

        public async Task<T> AddAsync(T entity, CancellationToken ct = default)
        {
            var entry = await DbSet.AddAsync(entity, ct);
            await Context.SaveChangesAsync(ct);
            return entry.Entity;
        }

        //Delete
        public async Task<int> RemoveAsync(T entity, CancellationToken ct = default)
        {
            DbSet.Remove(entity);
            return await Context.SaveChangesAsync(ct);
        }


        //IQueryables
        protected IQueryable<T> Query() => DbSet.AsQueryable();

        // Use for read-only queries — skips change tracking, lower memory overhead
        protected IQueryable<T> QueryNoTracking() => DbSet.AsNoTracking();

        // Use when querying with multiple collection .Include()s — prevents cartesian explosion
        protected IQueryable<T> QuerySplit() => DbSet.AsSplitQuery();

        // Read-only + split — best for read-heavy endpoints with deep includes
        protected IQueryable<T> QueryNoTrackingSplit() => DbSet.AsNoTracking().AsSplitQuery();

    }

    public abstract class BasePublicRepository<T>(AppDbContext context) : BaseRepository<T>(context)
    where T : class, IPublicEntity
    {
        protected async Task<T> GetByPublicIdAsync(Guid publicId, CancellationToken ct = default)
        {
            return await DbSet.FirstOrDefaultAsync(e => e.PublicId == publicId, ct)
                ?? throw new NotFoundException($"{typeof(T).Name} with publicId {publicId} not found");
        }

        protected Task<T?> FindByPublicIdAsync(Guid publicId, CancellationToken ct = default) =>
            DbSet.FirstOrDefaultAsync(e => e.PublicId == publicId, ct);
    }
}
