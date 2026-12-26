namespace GroveGames.ObjectPool;

public readonly ref struct ObjectRental<T> where T : class
{
    private readonly IObjectPool<T> _pool;
    private readonly T _item;

    public T Value => _item;

    public ObjectRental(IObjectPool<T> pool, T item)
    {
        _pool = pool;
        _item = item;
    }

    public void Dispose()
    {
        _pool.Return(_item);
    }
}
