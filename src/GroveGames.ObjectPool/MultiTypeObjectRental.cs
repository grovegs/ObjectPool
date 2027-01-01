namespace GroveGames.ObjectPool;

public readonly ref struct MultiTypeObjectRental<TBase, TDerived> where TBase : class where TDerived : class, TBase
{
    private readonly IMultiTypeObjectPool<TBase> _pool;
    private readonly TDerived _item;

    public TDerived Value => _item;

    public MultiTypeObjectRental(IMultiTypeObjectPool<TBase> pool, TDerived item)
    {
        _pool = pool;
        _item = item;
    }

    public void Dispose()
    {
        _pool.Return(_item);
    }
}
