using Object = UnityEngine.Object;
using Reflex.Injectors;
using Reflex.Logging;
using Reflex.Core;
using UnityEngine;
using System;

namespace Reflex.Factories.Mono
{
    public abstract class BaseMonoFactory<T> : IDisposable where T : MonoBehaviour
    {
        protected Container container;
        protected T original;
        protected bool factoryScope;

        private protected BaseMonoFactory()
        {
        }

        internal void Setup(Container container, T original, bool factoryScope)
        {
            this.container = container;
            this.original = original;
            this.factoryScope = factoryScope;
        }

        public void Dispose()
        {
            original = null;
            container = null;
        }

        protected static T CreateBasePrefab(out bool state, T original)
        {
            state = original.gameObject.activeSelf;
            original.gameObject.SetActive(false);
            try
            {
                return Object.Instantiate(original);
            }
            finally
            {
                original.gameObject.SetActive(state);
            }
        }

        protected static void InjectClone(GameObject clone, Container container, bool factoryScope)
        {
            if (factoryScope)
            {
                container = CreateFactoryScopeContainer(clone, container, static _ => { });
            }

            GameObjectInjector.InjectRecursive(clone, container);
        }

        protected static void InjectClone<TData>(GameObject clone, Container container, bool factoryScope,
            TData factoryData)
        {
            if (factoryScope)
            {
                container = CreateFactoryScopeContainer(clone, container, builder =>
                {
                    if (factoryData != null)
                    {
                        builder.RegisterValue(factoryData, new[] { typeof(TData) });
                    }
                });
            }

            GameObjectInjector.InjectRecursive(clone, container);
        }

        private static Container CreateFactoryScopeContainer(GameObject clone, Container parentContainer,
            Action<ContainerBuilder> installData)
        {
            var scope = clone.GetComponent<FactoryScope>();
            if (!scope)
                throw new MissingComponentException(
                    $"No component of type {nameof(FactoryScope)} was found on the object!");

            var scopeContainer = parentContainer.Scope(builder =>
            {
                builder.SetName($"{typeof(T)} ({clone.GetHashCode()})");
                scope.InstallBindings(builder);
                installData?.Invoke(builder);
                ReflexLogger.Log($"Factory ({typeof(T)}) Bindings Installed", LogLevel.Info, clone);
            });
            scope.scopeContainer = scopeContainer;
            return scopeContainer;
        }

        protected static T SetOriginalState(T clone, bool state)
        {
            clone.gameObject.SetActive(state);
            return clone;
        }
    }
}