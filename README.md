# GroveGames.ObjectPool

Reuse objects instead of creating new ones: fast pools for collections and your own types, plus GameObjects in Unity. C# for Unity, Godot and .NET.

[![Build Status](https://github.com/grovegs/ObjectPool/actions/workflows/release.yml/badge.svg)](https://github.com/grovegs/ObjectPool/actions/workflows/release.yml)
[![Checks](https://github.com/grovegs/ObjectPool/actions/workflows/checks.yml/badge.svg)](https://github.com/grovegs/ObjectPool/actions/workflows/checks.yml)
[![NuGet](https://img.shields.io/nuget/v/GroveGames.ObjectPool)](https://www.nuget.org/packages/GroveGames.ObjectPool)
[![Latest Release](https://img.shields.io/github/v/release/grovegs/ObjectPool)](https://github.com/grovegs/ObjectPool/releases/latest)

## Features

- **Generic Object Pooling**: Pool any reference type with customizable factory, rent, and return callbacks
- **Collection Pools**: Specialized pools for List, Dictionary, Queue, Stack, HashSet, LinkedList, and Array
- **Thread-Safe Variants**: Concurrent versions of all pools for multi-threaded scenarios
- **Multi-Type Pooling**: Pool multiple derived types with a single pool using frozen dictionaries
- **Rental Pattern**: Ref struct-based rentals for automatic return via `using` statements
- **Native AOT Compatible**: Fully supports ahead-of-time compilation for maximum performance
- **Unity Integration**: GameObjectPool and ComponentPool with automatic activation management
- **Godot**: The core library works in Godot through NuGet; the addon only carries the agent skill
- Test doubles for your own tests: `FakeObjectPool` and `FakePrefabPool` in the editor-only `GroveGames.ObjectPool.Unity.Testing` assembly

## .NET

Install via NuGet:

```bash
dotnet add package GroveGames.ObjectPool
```

### Basic Object Pooling

```csharp
using GroveGames.ObjectPool;

var pool = new ObjectPool<MyObject>(
    factory: () => new MyObject(),
    onRent: obj => obj.Initialize(),
    onReturn: obj => obj.Reset(),
    initialSize: 10,
    maxSize: 100
);

var obj = pool.Rent();
obj.DoWork();
pool.Return(obj);

pool.Dispose();
```

- **Rent** hands out the most recently returned object first, which is the one most likely to still be in the CPU cache.
- **Return** throws `ArgumentNullException` for `null`. When the pool already holds `maxSize` objects, the returned object is dropped, and disposed if it is `IDisposable`.
- **Warm** creates up to `initialSize` objects, stopping at `maxSize`, so calling it again never grows the pool past its limit.
- **Clear** and **Dispose** dispose the pooled objects that are `IDisposable`.
- **Return each object once.** The core pools do not check for an object returned twice, which would hand the same instance to two callers, or, when the pool is full, dispose an object the pool still holds. The Unity pools log an error and ignore it in the Editor and development builds.

### Using the Rental Pattern

The rental pattern provides automatic return via `using` statements with zero-allocation ref structs:

```csharp
using GroveGames.ObjectPool;

var pool = new ObjectPool<MyObject>(
    () => new MyObject(),
    null,
    obj => obj.Reset(),
    0,
    100
);

using (pool.Rent(out var obj))
{
    obj.DoWork();
}
```

### Collection Pools

Pool collections to avoid repeated allocations:

```csharp
using GroveGames.ObjectPool;

var listPool = new ListPool<int>(initialSize: 5, maxSize: 50);

var list = listPool.Rent();
list.Add(1);
list.Add(2);
list.Add(3);
listPool.Return(list);

using (listPool.Rent(out var items))
{
    items.Add(42);
    ProcessItems(items);
}
```

Available collection pools:

- `ListPool<T>` - Pools `List<T>` instances
- `DictionaryPool<TKey, TValue>` - Pools `Dictionary<TKey, TValue>` instances
- `QueuePool<T>` - Pools `Queue<T>` instances
- `StackPool<T>` - Pools `Stack<T>` instances
- `HashSetPool<T>` - Pools `HashSet<T>` instances
- `LinkedListPool<T>` - Pools `LinkedList<T>` instances
- `ArrayPool<T>` - Pools array instances, one pool per length. Pass `clearOnReturn: true` to clear each array the pool keeps when it is returned, so an array of references does not keep its old objects alive

### Thread-Safe Pools

Use concurrent pools for multi-threaded scenarios:

```csharp
using GroveGames.ObjectPool.Concurrent;

var concurrentPool = new ConcurrentObjectPool<MyObject>(
    () => new MyObject(),
    null,
    obj => obj.Reset(),
    10,
    100
);

var concurrentListPool = new ConcurrentListPool<int>(5, 50);
var concurrentDictPool = new ConcurrentDictionaryPool<string, int>(5, 50);
```

### Multi-Type Object Pool

Pool multiple derived types with a single pool interface:

```csharp
using GroveGames.ObjectPool;

public abstract class Enemy { }
public class Zombie : Enemy { }
public class Skeleton : Enemy { }
public class Ghost : Enemy { }

var multiPool = new MultiTypeObjectPool<Enemy>(builder => builder
    .AddPool(() => new Zombie(), null, null, 5, 20)
    .AddPool(() => new Skeleton(), null, null, 5, 20)
    .AddPool(() => new Ghost(), null, null, 3, 10));

Zombie zombie = multiPool.Rent<Zombie>();
Enemy skeleton = multiPool.Rent<Skeleton>();

multiPool.Return(zombie);
multiPool.Return(skeleton);
```

`Rent<T>()` returns a `T`. `Return` finds the pool by the object's own type or its nearest registered base type, so an object held as an `Enemy` still goes back to its `Skeleton` pool, and a factory may create a subclass of the registered type; an object of a type with no pool is ignored.

### Keyed Object Pool

Keep one pool per key, created the first time a key is used:

```csharp
using GroveGames.ObjectPool;

var bullets = new KeyedObjectPool<string, Bullet>(
    kind => new ObjectPool<Bullet>(() => new Bullet(kind), null, bullet => bullet.Reset(), 5, 50)
);

var bullet = bullets.Rent("plasma");
bullets.Return("plasma", bullet);

bullets.Warm("laser");
```

`IndexedObjectPool<T>` takes non-negative `int` keys and stores its pools in an array, so a lookup is a bounds check and an array read instead of a dictionary lookup. It suits dense indices, such as a table of prefabs or an enum whose values start at zero:

```csharp
public enum EffectKind
{
    Explosion,
    Smoke,
    Spark
}

var effects = new IndexedObjectPool<Effect>(
    index => new ObjectPool<Effect>(() => new Effect((EffectKind)index), null, null, 0, 20)
);

var smoke = effects.Rent((int)EffectKind.Smoke);
effects.Return((int)EffectKind.Smoke, smoke);
```

The array grows to the highest index used, so keep indices dense: an enum value of `1000` allocates 1001 slots.

### Core Components

- **`IObjectPool<T>`**: Core pooling interface with Rent, Return, Clear, and Dispose
- **`ObjectPool<T>`**: Main implementation with customizable callbacks
- **`ObjectRental<T>`**: Ref struct for automatic return via using statements
- **`ListPool<T>`, `DictionaryPool<TKey, TValue>`, etc.**: Specialized collection pools
- **`MultiTypeObjectPool<T>`**: Polymorphic pooling with frozen dictionary lookup
- **`MultiTypeObjectPoolBuilder<T>`**: Fluent builder for multi-type pools
- **`IKeyedObjectPool<TKey, TValue>`**: Interface for pools that keep one pool per key
- **`KeyedObjectPool<TKey, TValue>`**: Creates a pool per key on first use through a factory
- **`IIndexedObjectPool<T>`**: Interface for pools that keep one pool per non-negative `int` index
- **`IndexedObjectPool<T>`**: Array-backed indexed pool with non-negative `int` indices

### Concurrent Components

- **`ConcurrentObjectPool<T>`**: Thread-safe object pool
- **`ConcurrentListPool<T>`, `ConcurrentDictionaryPool<TKey, TValue>`, etc.**: Thread-safe collection pools
- **`ConcurrentMultiTypeObjectPool<T>`**: Thread-safe polymorphic pooling
- **`ConcurrentKeyedObjectPool<TKey, TValue>`**: Thread-safe keyed pool
- **`ConcurrentIndexedObjectPool<T>`**: Thread-safe array-backed indexed pool with lock-free lookups

## Unity

There are three installation steps required to use it in Unity.

1. Install `GroveGames.ObjectPool` from NuGet using [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity). Open Window from NuGet → Manage NuGet Packages, search "GroveGames.ObjectPool" and press Install.

2. Install the `GroveGames.ObjectPool.Unity` package by referencing the git URL:

    ```text
    https://github.com/grovegs/ObjectPool.git?path=src/GroveGames.ObjectPool.Unity/Packages/com.grovegames.objectpool
    ```

3. Create a `csc.rsp` file in your `Assets/` directory with the following content to enable C# 10 features:

    ```text
    -langversion:10
    -nullable:enable
    ```

With the Unity package, `GameObjectPool` and `ComponentPool` become available for pooling Unity objects with automatic activation/deactivation management.

### GameObjectPool

```csharp
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public class BulletSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private int _initialSize = 10;
    [SerializeField] private int _maxSize = 100;

    private GameObjectPool _pool;

    private void Awake()
    {
        _pool = new GameObjectPool(_bulletPrefab, transform, _initialSize, _maxSize);
    }

    public GameObject SpawnBullet()
    {
        return _pool.Rent();
    }

    public void DespawnBullet(GameObject bullet)
    {
        _pool.Return(bullet);
    }

    private void OnDestroy()
    {
        _pool.Dispose();
    }
}
```

### Returning a GameObject Later

`using (_pool.Rent(out var item))` returns the object when the block ends, so it suits work that finishes inside the block. An effect has to stay visible for a while: rent it, and return it when it is done.

```csharp
using System.Collections;
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public class EffectSpawner : MonoBehaviour
{
    [SerializeField] private GameObject _effectPrefab;
    [SerializeField] private float _effectDuration = 1f;
    private GameObjectPool _pool;

    private void Awake()
    {
        _pool = new GameObjectPool(_effectPrefab, transform, 5, 20);
    }

    public void SpawnEffect(Vector3 position)
    {
        var effect = _pool.Rent();
        effect.transform.position = position;
        StartCoroutine(ReturnEffect(effect));
    }

    private IEnumerator ReturnEffect(GameObject effect)
    {
        yield return new WaitForSeconds(_effectDuration);
        _pool.Return(effect);
    }

    private void OnDestroy()
    {
        _pool.Dispose();
    }
}
```

### ComponentPool

Pool specific components for type-safe access:

```csharp
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Enemy _enemyPrefab;
    [SerializeField] private int _maxEnemies = 50;

    private ComponentPool<Enemy> _pool;

    private void Awake()
    {
        _pool = new ComponentPool<Enemy>(_enemyPrefab, transform, 0, _maxEnemies);
    }

    public Enemy SpawnEnemy(Vector3 position)
    {
        var enemy = _pool.Rent();
        enemy.transform.position = position;
        enemy.Initialize();
        return enemy;
    }

    public void DespawnEnemy(Enemy enemy)
    {
        _pool.Return(enemy);
    }

    private void OnDestroy()
    {
        _pool.Dispose();
    }
}
```

### Returning a Component Later

A projectile is returned when it hits something or leaves the level, not when it is fired:

```csharp
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public class ProjectileSystem : MonoBehaviour
{
    [SerializeField] private Rigidbody _projectilePrefab;
    private ComponentPool<Rigidbody> _pool;

    private void Awake()
    {
        _pool = new ComponentPool<Rigidbody>(_projectilePrefab, transform, 10, 100);
    }

    public Rigidbody FireProjectile(Vector3 position, Vector3 velocity)
    {
        var projectile = _pool.Rent();
        projectile.transform.position = position;
        projectile.linearVelocity = velocity;
        return projectile;
    }

    public void ReturnProjectile(Rigidbody projectile)
    {
        _pool.Return(projectile);
    }

    private void OnDestroy()
    {
        _pool.Dispose();
    }
}
```

### KeyedComponentPool

Pool several prefabs of the same component type, one pool per key:

```csharp
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public class ShotSpawner : MonoBehaviour
{
    private KeyedComponentPool<Shot, Shot> _shots;

    private void Awake()
    {
        _shots = new KeyedComponentPool<Shot, Shot>(static prefab => prefab, transform, 0, 32);
    }

    public Shot Spawn(Shot prefab)
    {
        return _shots.Rent(prefab);
    }

    public void Despawn(Shot prefab, Shot shot)
    {
        _shots.Return(prefab, shot);
    }

    private void OnDestroy()
    {
        _shots.Dispose();
    }
}
```

Keys do not have to be prefabs. Any key works as long as the provider returns the prefab for it:

```csharp
var effects = new KeyedGameObjectPool<string>(address => LoadPrefab(address), effectsRoot, 2, 16);

var explosion = effects.Rent("Effects/Explosion");
effects.Return("Effects/Explosion", explosion);
```

### IndexedComponentPool

Use an index, such as an enum value, when prefabs live in a table:

```csharp
using GroveGames.ObjectPool.Unity;
using UnityEngine;

public enum EffectKind
{
    Explosion,
    Smoke
}

public class EffectPlayer : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] _effectPrefabs;

    private IndexedComponentPool<ParticleSystem> _effects;

    private void Awake()
    {
        _effects = new IndexedComponentPool<ParticleSystem>(index => _effectPrefabs[index], transform, 2, 16);
    }

    public ParticleSystem Play(EffectKind kind)
    {
        return _effects.Rent((int)kind);
    }

    public void Stop(EffectKind kind, ParticleSystem effect)
    {
        _effects.Return((int)kind, effect);
    }

    private void OnDestroy()
    {
        _effects.Dispose();
    }
}
```

### Unity Components

- **`GameObjectPool`**: Pools GameObjects with automatic activation/deactivation
- **`ComponentPool<T>`**: Pools Components with automatic activation/deactivation

Unity pools own their instances: `Warm` creates them inactive, so their `Awake` and `OnEnable` run on the first `Rent`, and never beyond `maxSize`. Destroyed instances do not count toward `maxSize`. `Return` moves an item back under the pool parent and destroys it when the pool is full, and `Clear`/`Dispose` destroy the pooled GameObjects.

- **`KeyedGameObjectPool<TKey>`**: One `GameObjectPool` per key, created on first use
- **`KeyedComponentPool<TKey, T>`**: One `ComponentPool<T>` per key, created on first use
- **`IndexedGameObjectPool`**: One `GameObjectPool` per index, stored in an array
- **`IndexedComponentPool<T>`**: One `ComponentPool<T>` per index, stored in an array

### Dependency Injection

When [GroveGames.DependencyInjection](https://github.com/grovegs/DependencyInjection) 0.6.0 or newer is installed, the optional `GroveGames.ObjectPool.Unity.DependencyInjection` assembly is compiled and adds pool registrations to `IContainerBuilder`. Each pool is registered as a singleton under its pool interface, its parent GameObject is created by the container, and the container disposes the pool and destroys its parent when it is disposed. Without the dependency injection package the assembly is skipped.

```csharp
using GroveGames.ObjectPool.Unity;

builder.AddComponentPool(_bulletPrefab, initialSize: 16, maxSize: 64);
builder.AddKeyedComponentPool<Shot, Shot>(prefab => prefab, initialSize: 0, maxSize: 32);
builder.AddIndexedGameObjectPool(index => _effects[index], initialSize: 0, maxSize: 16);
```

| Extension                        | Registers                            |
| -------------------------------- | ------------------------------------ |
| `AddComponentPool<T>`            | `IObjectPool<T>`                     |
| `AddGameObjectPool`              | `IObjectPool<GameObject>`            |
| `AddKeyedComponentPool<TKey, T>` | `IKeyedObjectPool<TKey, T>`          |
| `AddKeyedGameObjectPool<TKey>`   | `IKeyedObjectPool<TKey, GameObject>` |
| `AddIndexedComponentPool<T>`     | `IIndexedObjectPool<T>`              |
| `AddIndexedGameObjectPool`       | `IIndexedObjectPool<GameObject>`     |

The keyed and indexed pools also accept a factory that receives the container's `IObjectResolver` and returns the prefab provider. Use it when the prefabs come from a service that is only available once the container is built, such as prefabs loaded at runtime:

```csharp
builder.AddIndexedComponentPool<Target>(resolver => resolver.Resolve<ITargetLoader>().Get, initialSize: 0, maxSize: 64);
```

## Godot

Install the core library via NuGet. There are no Godot-specific pools; use `ObjectPool<T>` and the other core pools with nodes and your own create and return callbacks.

```bash
dotnet add package GroveGames.ObjectPool
```

The addon from the [latest release](https://github.com/grovegs/ObjectPool/releases/latest) holds the agent skill. Extract it to your project's `addons` folder and enable it in Project Settings → Plugins.

```text
res://
├── addons/
│   └── GroveGames.ObjectPool/
│       ├── plugin.cfg
│       └── ...
└── ...
```

## Architecture

### Performance Optimizations

1. **Ref Struct Rentals**: Zero-allocation automatic return pattern
2. **Frozen Dictionaries**: O(1) type lookup for multi-type pools (a plain `Dictionary` on netstandard2.1)
3. **Stack-Based Storage**: `ObjectPool` and the Unity pools hand out the most recently returned item first (LIFO); `ConcurrentObjectPool` is FIFO
4. **Native AOT**: Full compatibility with ahead-of-time compilation
5. **No Boxing**: Generic constraints ensure no boxing allocations

## Development

```bash
dotnet test
```

## Contributing

Contributions are welcome. Please read the [contribution guide](https://github.com/grovegs/.github/blob/main/CONTRIBUTING.md) first.

## License

Copyright © Grove Games. GroveGames.ObjectPool is open source under the [MIT license](LICENSE).

[![Grove Games](https://raw.githubusercontent.com/grovegs/.github/main/images/grove-games.svg)](https://grove.gs)
