using System.Collections.Generic;
using Reflex.Enums;
using Reflex.Pools.Interfaces;
using Reflex.Core;
using System;

namespace Reflex.Pools
{
    public abstract class BasePool<T> : IDisposable
    {
        protected Container container;
        protected readonly Stack<T> inactive = new Stack<T>();

        protected int minSize;
        protected int maxSize;
        protected int preWarmSize;
        protected int retainLimit;
        private bool _isDisposed;

        protected bool IsDisposed => _isDisposed;

        private protected BasePool()
        {
        }

        internal void Setup(Container container, int minSize, int maxSize, int preWarmSize,
            PoolRetentionPolicy retentionPolicy = PoolRetentionPolicy.MaxSize)
        {
            ValidateSizes(minSize, maxSize, preWarmSize);

            this.container = container;
            this.minSize = minSize;
            this.maxSize = maxSize;
            this.preWarmSize = preWarmSize;
            retainLimit = retentionPolicy switch
            {
                PoolRetentionPolicy.MinSize => minSize,
                PoolRetentionPolicy.PreWarmSize => preWarmSize,
                PoolRetentionPolicy.MaxSize => maxSize,
                _ => throw new ArgumentOutOfRangeException(nameof(retentionPolicy), retentionPolicy,
                    "Unhandled PoolRetentionPolicy.")
            };

            PreWarm();
        }

        internal static void ValidateSizes(int minSize, int maxSize, int preWarmSize)
        {
            if (minSize < 0)
                throw new ArgumentOutOfRangeException(nameof(minSize), "MinSize cannot be negative.");

            if (maxSize < minSize)
                throw new ArgumentOutOfRangeException(nameof(maxSize), "MaxSize cannot be less than MinSize.");

            if (preWarmSize < minSize || preWarmSize > maxSize)
                throw new ArgumentOutOfRangeException(nameof(preWarmSize),
                    "PreWarmSize must be between MinSize and MaxSize.");
        }

        protected void ThrowIfDisposed()
        {
            if (_isDisposed)
                throw new ObjectDisposedException(GetType().Name);
        }

        private void PreWarm()
        {
            for (var i = 0; i < preWarmSize; i++)
            {
                var instance = CreateInstance();
                OnReturn(instance);
                inactive.Push(instance);
            }
        }

        public T Take()
        {
            ThrowIfDisposed();
            var instance = inactive.Count > 0 ? inactive.Pop() : CreateInstance();
            OnTake(instance);
            if (instance is IPoolable poolable)
            {
                poolable.OnSpawn();
            }

            return instance;
        }

        public void Return(T instance)
        {
            ThrowIfDisposed();
            if (instance is IPoolable poolable)
            {
                poolable.OnDespawn();
            }

            if (inactive.Count >= retainLimit)
            {
                DestroyInstance(instance);
            }
            else
            {
                OnReturn(instance);
                inactive.Push(instance);
            }
        }

        public virtual void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            while (inactive.Count > 0)
            {
                DestroyInstance(inactive.Pop());
            }

            container = null;
        }

        protected abstract T CreateInstance();
        protected abstract void DestroyInstance(T instance);
        protected abstract void OnTake(T instance);
        protected abstract void OnReturn(T instance);
    }
}