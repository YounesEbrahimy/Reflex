using Reflex.DataTypes.Interfaces;
using Reflex.Pools.Interfaces;
using UnityEngine;

namespace Reflex.Pools.Mono
{
    public class MonoPool<T> : BaseMonoPool<T> where T : MonoBehaviour
    {
    }

    public class MonoPool<TData, T> : BaseMonoPool<T> where T : MonoBehaviour, IData<TData>
    {
        public T Take(TData data)
        {
            ThrowIfDisposed();
            var instance = inactive.Count > 0 ? inactive.Pop() : CreateInstance();
            instance.Data = data;
            OnTake(instance);
            if (instance is IPoolable poolable)
            {
                poolable.OnSpawn();
            }

            return instance;
        }
    }
}