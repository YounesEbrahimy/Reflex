using System;
using Reflex.DataTypes.Interfaces;
using Reflex.Generics.Interfaces;
using Reflex.Factories.Plain;
using Reflex.Attributes;
using FluentAssertions;
using NUnit.Framework;
using Reflex.Enums;
using Reflex.Core;
using UnityEngine;

namespace Reflex.EditModeTests
{
    internal class ForkFactoryTests
    {
        private interface IDependency
        {
        }

        private class Dependency : IDependency
        {
        }

        private class SimplePlayer : IInitializable
        {
            [Inject] public IDependency dependency { get; set; }
            public bool Initialized { get; private set; } = false;

            public void Initialize()
            {
                Initialized = true;
            }
        }

        private class SimplePlayerFactory : Factory<SimplePlayer>
        {
        }

        private struct SimplePlayerData
        {
            public string Name;
            public int Score;
        }

        private class PlayerWithData : IData<SimplePlayerData>, IInitializable
        {
            SimplePlayerData IData<SimplePlayerData>.Data { get; set; }
            [Inject] public IDependency dependency { get; set; }
            public bool Initialized { get; private set; } = false;

            public void Initialize()
            {
                Initialized = true;
            }
        }

        private class PlayerWithDataFactory : Factory<SimplePlayerData, PlayerWithData>
        {
        }

        [Test]
        public void Create_StandardFactory_ShouldInstantiateInjectAndInitialize()
        {
            var builder = new ContainerBuilder();
            builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
            builder.BindFactory<SimplePlayer, SimplePlayerFactory>(Lifetime.Singleton);
            var container = builder.Build();

            var factory = container.Single<SimplePlayerFactory>();
            factory.Should().NotBeNull();

            var player = factory.Create();
            player.Should().NotBeNull();
            player.dependency.Should().NotBeNull();
            player.dependency.Should().BeOfType<Dependency>();
            player.Initialized.Should().BeTrue();
        }

        [Test]
        public void Create_ParameterizedFactory_ShouldInstantiateInjectAssignDataAndInitialize()
        {
            var builder = new ContainerBuilder();
            builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
            builder.BindFactory<PlayerWithData, PlayerWithDataFactory>(Lifetime.Singleton);
            var container = builder.Build();

            var factory = container.Single<PlayerWithDataFactory>();
            factory.Should().NotBeNull();

            var testData = new SimplePlayerData { Name = "Joseph", Score = 100 };
            var player = factory.Create(testData);

            player.Should().NotBeNull();
            player.dependency.Should().NotBeNull();
            player.dependency.Should().BeOfType<Dependency>();
            ((IData<SimplePlayerData>)player).Data.Name.Should().Be("Joseph");
            ((IData<SimplePlayerData>)player).Data.Score.Should().Be(100);
            player.Initialized.Should().BeTrue();
        }

        private class DummyScriptableObject : ScriptableObject
        {
        }

        private class DummyScriptableObjectFactory : Factory<DummyScriptableObject>
        {
        }

        [Test]
        public void BindFactory_UnityObjectType_ShouldThrowInvalidOperationException()
        {
            var builder = new ContainerBuilder();
            Action act = () => builder.BindFactory<DummyScriptableObject, DummyScriptableObjectFactory>();
            act.Should().Throw<InvalidOperationException>();
        }

        private class ConstructorInjectedProduct : IInitializable
        {
            public IDependency CtorDependency { get; }
            [Inject] public IDependency AttrDependency { get; private set; }
            public int InitCount { get; private set; }

            public ConstructorInjectedProduct(IDependency dependency)
            {
                CtorDependency = dependency;
            }

            public void Initialize() => InitCount++;
        }

        private class ConstructorInjectedProductFactory : Factory<ConstructorInjectedProduct>
        {
        }

        private class ConstructorInjectedDataProduct : IData<SimplePlayerData>, IInitializable
        {
            public SimplePlayerData Data { get; set; }
            public IDependency CtorDependency { get; }
            public SimplePlayerData DataDuringAttributeInject { get; private set; }
            public SimplePlayerData DataDuringInitialize { get; private set; }
            public int InitCount { get; private set; }

            public ConstructorInjectedDataProduct(IDependency dependency)
            {
                CtorDependency = dependency;
            }

            [Inject]
            private void Inject() => DataDuringAttributeInject = Data;

            public void Initialize()
            {
                InitCount++;
                DataDuringInitialize = Data;
            }
        }

        private class ConstructorInjectedDataProductFactory : Factory<SimplePlayerData, ConstructorInjectedDataProduct>
        {
        }

        [Test]
        public void Create_StandardFactory_ShouldSupportConstructorInjection()
        {
            var builder = new ContainerBuilder();
            builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
            builder.BindFactory<ConstructorInjectedProduct, ConstructorInjectedProductFactory>();
            var container = builder.Build();

            var product = container.Single<ConstructorInjectedProductFactory>().Create();

            product.CtorDependency.Should().NotBeNull();
            product.AttrDependency.Should().BeSameAs(product.CtorDependency);
            product.InitCount.Should().Be(1);
        }

        [Test]
        public void Create_ParameterizedFactory_ShouldSupportConstructorInjection_AndAssignDataBeforeAttributeInjectAndInitialize()
        {
            var builder = new ContainerBuilder();
            builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
            builder.BindFactory<ConstructorInjectedDataProduct, ConstructorInjectedDataProductFactory>();
            var container = builder.Build();

            var data = new SimplePlayerData { Name = "Elena", Score = 250 };
            var product = container.Single<ConstructorInjectedDataProductFactory>().Create(data);

            product.CtorDependency.Should().NotBeNull();
            product.DataDuringAttributeInject.Name.Should().Be("Elena");
            product.DataDuringAttributeInject.Score.Should().Be(250);
            product.DataDuringInitialize.Name.Should().Be("Elena");
            product.DataDuringInitialize.Score.Should().Be(250);
            product.InitCount.Should().Be(1);
        }
    }
}