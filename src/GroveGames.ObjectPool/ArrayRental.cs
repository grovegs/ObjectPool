namespace GroveGames.ObjectPool;

public readonly ref struct ArrayRental<T> where T : notnull
{
    private readonly IArrayPool<T> _pool;
    private readonly T[] _array;

    public T[] Value => _array;

    public ArrayRental(IArrayPool<T> pool, T[] array)
    {
        _pool = pool;
        _array = array;
    }

    public void Dispose()
    {
        _pool.Return(_array);
    }
}
