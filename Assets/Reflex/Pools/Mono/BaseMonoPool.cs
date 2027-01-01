using Reflex.Enums;
using Reflex.Injectors;
using Reflex.Core;
using UnityEngine;

namespace Reflex.Pools.Mono
{
    public abstract class BaseMonoPool<T> : BasePool<T> where T : MonoBehaviour
    {
        private T prefab;
        private Transform poolRoot;

        internal void Setup(Container container, T prefab, int minSize, int maxSize, int preWarmSize,
            PoolRetentionPolicy retentionPolicy = PoolRetentionPolicy.MaxSize)
        {
            ValidateSizes(minSize, maxSize, preWarmSize);

            this.prefab = prefab;

            var poolName = $"[MonoPool<{typeof(T).Name}>]";
            var go = new GameObject(poolName);
            go.transform.SetParent(PoolParent.Root);
            poolRoot = go.transform;

            base.Setup(container, minSize, maxSize, preWarmSize, retentionPolicy);
        }

        protected override T CreateInstance()
        {
            var instance = Object.Instantiate(prefab, PoolParent.Staging);
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(poolRoot, worldPositionStays: false);

            GameObjectInjector.InjectRecursive(instance.gameObject, container);

            return instance;
        }

        protected override void DestroyInstance(T instance)
        {
            if (instance != null && instance.gameObject != null)
            {
                Object.Destroy(instance.gameObject);
            }
        }

        protected override void OnTake(T instance)
        {
            instance.gameObject.SetActive(true);
        }

        protected override void OnReturn(T instance)
        {
            instance.gameObject.SetActive(false);
            instance.transform.SetParent(poolRoot);
        }

        public override void Dispose()
        {
            base.Dispose();
            if (poolRoot != null)
            {
                Object.Destroy(poolRoot.gameObject);
            }

            prefab = null;
        }
    }
}