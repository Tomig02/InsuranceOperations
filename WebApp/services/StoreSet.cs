using WebApp.Models;

namespace WebApp.Services;

public sealed class StoreSet<T> where T : Entity
{
    private readonly List<T> _items = [];
    private readonly object _sync = new();

    public IReadOnlyList<T> All
    {
        get
        {
            lock (_sync)
            {
                return _items.ToList();
            }
        }
    }

    public T? Get(Guid id)
    {
        lock (_sync)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }
    }

    public T Save(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        lock (_sync)
        {
            if (entity.Id == Guid.Empty)
            {
                entity.Id = Guid.NewGuid();
                entity.CreatedAt = DateTime.UtcNow;
            }

            if (_items.All(item => item.Id != entity.Id))
            {
                _items.Add(entity);
            }

            entity.UpdatedAt = DateTime.UtcNow;
            return entity;
        }
    }

    public bool Remove(Guid id)
    {
        lock (_sync)
        {
            var entity = _items.FirstOrDefault(item => item.Id == id);

            if (entity is null)
            {
                return false;
            }

            _items.Remove(entity);
            return true;
        }
    }
}
