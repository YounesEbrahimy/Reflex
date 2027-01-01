using Reflex.Generics.Interfaces;
using Reflex.Injectors;
using Reflex.Core;
using System;

namespace Reflex.Factories.Plain
{
    public abstract class BaseFactory<T> : IDisposable
    {
        protected Container container;

        private protected BaseFactory()
        {
        }

        internal void Setup(Container container)
        {
            this.container = container;
        }

        public void Dispose()
        {
            container = null;
        }

        protected static T CreateInstance(Container container)
        {
            return (T)ConstructorInjector.Construct(typeof(T), container);
        }

        protected static T ProcessInstance(T instance, Container container)
        {
            AttributeInjector.Inject(instance, container);
            if (instance is IInitializable initializable) initializable.Initialize();
            return instance;
        }
    }
}