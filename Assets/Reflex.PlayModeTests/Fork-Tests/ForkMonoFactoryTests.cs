using Resolution = Reflex.Enums.Resolution;
using Reflex.DataTypes.Interfaces;
using Object = UnityEngine.Object;
using Reflex.Factories.Mono;
using Reflex.Attributes;
using FluentAssertions;
using NUnit.Framework;
using Reflex.Enums;
using Reflex.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Reflex.PlayModeTests
{
    internal class ForkMonoFactoryTests
    {
        #region Models & Helper Classes

        private interface IDependency
        {
        }

        private class Dependency : IDependency
        {
        }

        private class TestMonoBehaviour : MonoBehaviour
        {
            [Inject] public IDependency dependency { get; set; }
        }

        private class TestMonoFactory : MonoFactory<TestMonoBehaviour>
        {
        }

        public struct TestMonoData
        {
            public string Label;
            public int ID;
        }

        private class TestParameterizedMonoBehaviour : MonoBehaviour, IData<TestMonoData>
        {
            TestMonoData IData<TestMonoData>.Data { get; set; }
            [Inject] public IDependency dependency { get; set; }
        }

        private class TestParameterizedMonoFactory : MonoFactory<TestMonoData, TestParameterizedMonoBehaviour>
        {
        }

        private class LifecycleDataMonoBehaviour : MonoBehaviour, IData<TestMonoData>
        {
            public TestMonoData Data { get; set; }
            public TestMonoData DataInInjectMethod { get; private set; }
            public TestMonoData DataInAwake { get; private set; }
            public TestMonoData DataInOnEnable { get; private set; }

            [Inject]
            private void Construct() => DataInInjectMethod = Data;

            private void Awake() => DataInAwake = Data;
            private void OnEnable() => DataInOnEnable = Data;
        }

        private class LifecycleDataMonoFactory : MonoFactory<TestMonoData, LifecycleDataMonoBehaviour>
        {
        }

        private interface IFactoryPayload
        {
            string Value { get; }
        }

        private class ConcreteFactoryPayload : IFactoryPayload
        {
            public string Value { get; set; }
        }

        private class InterfaceDataMonoBehaviour : MonoBehaviour, IData<IFactoryPayload>
        {
            public IFactoryPayload Data { get; set; }
            [Inject] public IFactoryPayload InjectedPayload { get; set; }
        }

        private class InterfaceDataFactoryScope : FactoryScope
        {
            public override void InstallBindings(ContainerBuilder builder)
            {
            }
        }

        private class InterfaceDataMonoFactory : MonoFactory<IFactoryPayload, InterfaceDataMonoBehaviour>
        {
        }

        private class LifecycleOrderMonoBehaviour : MonoBehaviour
        {
            [Inject] public IDependency Dependency { get; private set; }
            public List<string> ExecutionOrder { get; } = new();
            public IDependency DependencyInAwake { get; private set; }
            public IDependency DependencyInOnEnable { get; private set; }

            [Inject]
            private void Construct() => ExecutionOrder.Add("Inject");

            private void Awake()
            {
                ExecutionOrder.Add("Awake");
                DependencyInAwake = Dependency;
            }

            private void OnEnable()
            {
                ExecutionOrder.Add("OnEnable");
                DependencyInOnEnable = Dependency;
            }
        }

        private class LifecycleOrderMonoFactory : MonoFactory<LifecycleOrderMonoBehaviour>
        {
        }

        private interface IScopedDependency
        {
        }

        private class ScopedDependency : IScopedDependency, IDisposable
        {
            public static bool Disposed { get; set; } = false;
            public void Dispose() => Disposed = true;
        }

        private class TestScopedMonoBehaviour : MonoBehaviour
        {
            [Inject] public IScopedDependency ScopedDep { get; set; }
        }

        private class TestFactoryScope : FactoryScope
        {
            public override void InstallBindings(ContainerBuilder builder)
            {
                builder.Bind<IScopedDependency, ScopedDependency>(Lifetime.Scoped);
            }
        }

        private class TestScopedMonoFactory : MonoFactory<TestScopedMonoBehaviour>
        {
        }

        // --- 3-Level Nesting Scope Models ---

        private interface ILevel1Service
        {
        }

        private class Level1Service : ILevel1Service, IDisposable
        {
            public static bool Disposed { get; set; }
            public void Dispose() => Disposed = true;
        }

        private interface ILevel2Service
        {
        }

        private class Level2Service : ILevel2Service, IDisposable
        {
            public static bool Disposed { get; set; }
            public void Dispose() => Disposed = true;
        }

        private class Level1MonoBehaviour : MonoBehaviour, IData<Level1Data>
        {
            Level1Data IData<Level1Data>.Data { get; set; }
        }

        private class Level1Factory : MonoFactory<Level1Data, Level1MonoBehaviour>
        {
        }

        private class Level1Data
        {
        }

        private class Level2MonoBehaviour : MonoBehaviour, IData<Level2Data>
        {
            [Inject] public Level1Data level1Data;
            Level2Data IData<Level2Data>.Data { get; set; }
        }

        private class Level2Factory : MonoFactory<Level2Data, Level2MonoBehaviour>
        {
        }

        private class Level2Data
        {
        }

        private class Level3MonoBehaviour : MonoBehaviour, IData<Level3Data>
        {
            [Inject] public Level1Data level1Data;
            [Inject] public Level2Data level2Data;
            [Inject] public ILevel2Service level2Service { get; set; }
            Level3Data IData<Level3Data>.Data { get; set; }
        }

        private class Level3Factory : MonoFactory<Level3Data, Level3MonoBehaviour>
        {
        }

        private class Level3Data
        {
        }

        private class Level1Scope : FactoryScope
        {
            public static Level2MonoBehaviour Level2Prefab { get; set; }

            public override void InstallBindings(ContainerBuilder builder)
            {
                builder.BindMonoFactory<Level2MonoBehaviour, Level2Factory>(Level2Prefab, hasFactoryScope: true);
                builder.Bind<ILevel1Service, Level1Service>(Lifetime.Scoped, Resolution.Eager);
            }
        }

        private class Level2Scope : FactoryScope
        {
            public static Level3MonoBehaviour Level3Prefab { get; set; }

            public override void InstallBindings(ContainerBuilder builder)
            {
                builder.BindMonoFactory<Level3MonoBehaviour, Level3Factory>(Level3Prefab, hasFactoryScope: false);
                builder.Bind<ILevel2Service, Level2Service>(Lifetime.Scoped, Resolution.Eager);
            }
        }

        #endregion

        [Test]
        public void Create_StandardMonoFactoryWithoutScope_ShouldInstantiateAndInject()
        {
            GameObject prefabGo = null;
            TestMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<TestMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<TestMonoBehaviour, TestMonoFactory>(component, hasFactoryScope: false);
                var container = builder.Build();

                var factory = container.Single<TestMonoFactory>();
                factory.Should().NotBeNull();

                clone = factory.Create();
                clone.Should().NotBeNull();
                clone.dependency.Should().NotBeNull();
                clone.dependency.Should().BeOfType<Dependency>();
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_ParameterizedMonoFactoryWithoutScope_ShouldInstantiateInjectAndAssignData()
        {
            GameObject prefabGo = null;
            TestParameterizedMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<TestParameterizedMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<TestParameterizedMonoBehaviour, TestParameterizedMonoFactory>(component,
                    hasFactoryScope: false);
                var container = builder.Build();

                var factory = container.Single<TestParameterizedMonoFactory>();
                factory.Should().NotBeNull();

                var testData = new TestMonoData { Label = "Level1_Enemy", ID = 42 };
                clone = factory.Create(testData);

                clone.Should().NotBeNull();
                clone.dependency.Should().NotBeNull();
                clone.dependency.Should().BeOfType<Dependency>();
                ((IData<TestMonoData>)clone).Data.Label.Should().Be("Level1_Enemy");
                ((IData<TestMonoData>)clone).Data.ID.Should().Be(42);
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_StandardMonoFactoryWithScope_ShouldSetupScopeAndDisposeOnDestroy()
        {
            ScopedDependency.Disposed = false;
            GameObject prefabGo = null;
            TestScopedMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<TestScopedMonoBehaviour>();
                prefabGo.AddComponent<TestFactoryScope>();

                var builder = new ContainerBuilder();
                builder.BindMonoFactory<TestScopedMonoBehaviour, TestScopedMonoFactory>(component,
                    hasFactoryScope: true);
                var container = builder.Build();

                var factory = container.Single<TestScopedMonoFactory>();
                factory.Should().NotBeNull();

                clone = factory.Create();
                clone.Should().NotBeNull();
                clone.ScopedDep.Should().NotBeNull();
                clone.ScopedDep.Should().BeOfType<ScopedDependency>();

                var scope = clone.GetComponent<TestFactoryScope>();
                scope.Should().NotBeNull();
                scope.scopeContainer.Should().NotBeNull();

                Object.DestroyImmediate(clone.gameObject);
                clone = null;

                ScopedDependency.Disposed.Should().BeTrue();
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_NestedScopes_ShouldInjectAndDisposeRecursive()
        {
            Level1Service.Disposed = false;
            Level2Service.Disposed = false;

            GameObject p1 = null;
            GameObject p2 = null;
            GameObject p3 = null;

            Level1MonoBehaviour clone1 = null;
            Level2MonoBehaviour clone2 = null;
            Level3MonoBehaviour clone3 = null;

            try
            {
                p3 = new GameObject("Prefab3");
                var comp3 = p3.AddComponent<Level3MonoBehaviour>();
                Level2Scope.Level3Prefab = comp3;

                p2 = new GameObject("Prefab2");
                var comp2 = p2.AddComponent<Level2MonoBehaviour>();
                p2.AddComponent<Level2Scope>();
                Level1Scope.Level2Prefab = comp2;

                p1 = new GameObject("Prefab1");
                var comp1 = p1.AddComponent<Level1MonoBehaviour>();
                p1.AddComponent<Level1Scope>();

                var builder = new ContainerBuilder();
                builder.BindMonoFactory<Level1MonoBehaviour, Level1Factory>(comp1, hasFactoryScope: true);
                var container = builder.Build();

                var factory1 = container.Single<Level1Factory>();
                var data1 = new Level1Data();
                clone1 = factory1.Create(data1);
                clone1.Should().NotBeNull();
                ((IData<Level1Data>)clone1).Data.Should().NotBeNull();
                ((IData<Level1Data>)clone1).Data.Should().BeSameAs(data1);
                var scope1 = clone1.GetComponent<Level1Scope>();
                scope1.Should().NotBeNull();
                var container1 = scope1.scopeContainer;
                container1.Should().NotBeNull();

                var factory2 = container1.Resolve<Level2Factory>();
                var data2 = new Level2Data();
                clone2 = factory2.Create(data2);
                clone2.Should().NotBeNull();
                ((IData<Level2Data>)clone2).Data.Should().NotBeNull();
                ((IData<Level2Data>)clone2).Data.Should().BeSameAs(data2);
                clone2.level1Data.Should().NotBeNull();
                clone2.level1Data.Should().BeSameAs(data1);
                var scope2 = clone2.GetComponent<Level2Scope>();
                scope2.Should().NotBeNull();
                var container2 = scope2.scopeContainer;
                container2.Should().NotBeNull();

                var factory3 = container2.Resolve<Level3Factory>();
                var data3 = new Level3Data();
                clone3 = factory3.Create(data3);
                clone3.Should().NotBeNull();
                ((IData<Level3Data>)clone3).Data.Should().NotBeNull();
                ((IData<Level3Data>)clone3).Data.Should().BeSameAs(data3);
                clone3.level1Data.Should().NotBeNull();
                clone3.level1Data.Should().BeSameAs(data1);
                clone3.level2Data.Should().NotBeNull();
                clone3.level2Data.Should().BeSameAs(data2);

                clone3.level2Service.Should().NotBeNull();
                clone3.level2Service.Should().BeOfType<Level2Service>();

                Object.DestroyImmediate(clone1.gameObject);
                clone1 = null;

                Level1Service.Disposed.Should().BeTrue();
                Level2Service.Disposed.Should().BeTrue();
            }
            finally
            {
                if (clone3 != null) Object.DestroyImmediate(clone3.gameObject);
                if (clone2 != null) Object.DestroyImmediate(clone2.gameObject);
                if (clone1 != null) Object.DestroyImmediate(clone1.gameObject);
                if (p3 != null) Object.DestroyImmediate(p3);
                if (p2 != null) Object.DestroyImmediate(p2);
                if (p1 != null) Object.DestroyImmediate(p1);
            }
        }

        [Test]
        public void Create_ParameterizedMonoFactory_ShouldAssignDataBeforeInjectAwakeAndOnEnable()
        {
            GameObject prefabGo = null;
            LifecycleDataMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<LifecycleDataMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.BindMonoFactory<LifecycleDataMonoBehaviour, LifecycleDataMonoFactory>(component,
                    hasFactoryScope: false);
                var container = builder.Build();

                var factory = container.Single<LifecycleDataMonoFactory>();
                var testData = new TestMonoData { Label = "Boss", ID = 99 };

                clone = factory.Create(testData);

                clone.DataInInjectMethod.Label.Should().Be("Boss");
                clone.DataInInjectMethod.ID.Should().Be(99);
                clone.DataInAwake.Label.Should().Be("Boss");
                clone.DataInAwake.ID.Should().Be(99);
                clone.DataInOnEnable.Label.Should().Be("Boss");
                clone.DataInOnEnable.ID.Should().Be(99);
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_ParameterizedMonoFactoryWithScopeAndInterfaceData_ShouldBindDeclaredContractOnly()
        {
            GameObject prefabGo = null;
            InterfaceDataMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<InterfaceDataMonoBehaviour>();
                prefabGo.AddComponent<InterfaceDataFactoryScope>();

                var builder = new ContainerBuilder();
                builder.BindMonoFactory<InterfaceDataMonoBehaviour, InterfaceDataMonoFactory>(component,
                    hasFactoryScope: true);
                var container = builder.Build();

                var factory = container.Single<InterfaceDataMonoFactory>();
                var payload = new ConcreteFactoryPayload { Value = "PayloadValue" };

                clone = factory.Create(payload);

                clone.Data.Should().BeSameAs(payload);
                clone.InjectedPayload.Should().BeSameAs(payload);

                var scope = clone.GetComponent<InterfaceDataFactoryScope>();
                scope.scopeContainer.HasBinding<IFactoryPayload>().Should().BeTrue();
                scope.scopeContainer.HasBinding<ConcreteFactoryPayload>().Should().BeFalse();
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_ShouldInjectBeforeAwakeAndOnEnable_RestoreOriginalState_AndSpawnInActiveScene()
        {
            GameObject prefabGo = null;
            LifecycleOrderMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<LifecycleOrderMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<LifecycleOrderMonoBehaviour, LifecycleOrderMonoFactory>(component);
                var container = builder.Build();

                var factory = container.Single<LifecycleOrderMonoFactory>();
                clone = factory.Create();

                prefabGo.activeSelf.Should().BeTrue();
                clone.gameObject.activeSelf.Should().BeTrue();
                clone.gameObject.activeInHierarchy.Should().BeTrue();
                clone.gameObject.scene.Should().Be(SceneManager.GetActiveScene());
                string.Join(",", clone.ExecutionOrder).Should().Be("Inject,Awake,OnEnable");
                clone.DependencyInAwake.Should().NotBeNull();
                clone.DependencyInOnEnable.Should().NotBeNull();
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_WithInactiveOriginal_ShouldReturnInactiveClone_WithoutRunningAwakeOrOnEnable()
        {
            GameObject prefabGo = null;
            LifecycleOrderMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("InactivePrefab");
                prefabGo.SetActive(false);
                var component = prefabGo.AddComponent<LifecycleOrderMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<LifecycleOrderMonoBehaviour, LifecycleOrderMonoFactory>(component);
                var container = builder.Build();

                var factory = container.Single<LifecycleOrderMonoFactory>();
                clone = factory.Create();

                prefabGo.activeSelf.Should().BeFalse();
                clone.gameObject.activeSelf.Should().BeFalse();
                clone.Dependency.Should().NotBeNull();
                string.Join(",", clone.ExecutionOrder).Should().Be("Inject");
                clone.gameObject.scene.Should().Be(SceneManager.GetActiveScene());
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_ShouldPreserveOriginalTransform()
        {
            GameObject prefabGo = null;
            TestMonoBehaviour clone = null;
            try
            {
                prefabGo = new GameObject("Prefab");
                prefabGo.transform.position = new Vector3(4f, 5f, 6f);
                prefabGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                prefabGo.transform.localScale = new Vector3(2f, 2f, 2f);
                var component = prefabGo.AddComponent<TestMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<TestMonoBehaviour, TestMonoFactory>(component);
                var container = builder.Build();

                var factory = container.Single<TestMonoFactory>();
                clone = factory.Create();

                clone.transform.position.Should().Be(prefabGo.transform.position);
                Quaternion.Angle(clone.transform.rotation, prefabGo.transform.rotation).Should().BeLessThan(0.01f);
                clone.transform.localScale.Should().Be(prefabGo.transform.localScale);
            }
            finally
            {
                if (clone != null) Object.DestroyImmediate(clone.gameObject);
                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void Create_BurstOf100Instances_ShouldAllBeInjectedActiveAndInActiveScene()
        {
            GameObject prefabGo = null;
            var clones = new List<LifecycleOrderMonoBehaviour>(100);
            try
            {
                prefabGo = new GameObject("Prefab");
                var component = prefabGo.AddComponent<LifecycleOrderMonoBehaviour>();

                var builder = new ContainerBuilder();
                builder.Bind<IDependency, Dependency>(Lifetime.Singleton);
                builder.BindMonoFactory<LifecycleOrderMonoBehaviour, LifecycleOrderMonoFactory>(component);
                var container = builder.Build();

                var factory = container.Single<LifecycleOrderMonoFactory>();
                var activeScene = SceneManager.GetActiveScene();

                for (var i = 0; i < 100; i++)
                {
                    var clone = factory.Create();
                    clones.Add(clone);
                    clone.gameObject.activeSelf.Should().BeTrue();
                    clone.gameObject.scene.Should().Be(activeScene);
                    clone.DependencyInAwake.Should().NotBeNull();
                    clone.DependencyInOnEnable.Should().NotBeNull();
                }

                prefabGo.activeSelf.Should().BeTrue();
            }
            finally
            {
                for (var i = 0; i < clones.Count; i++)
                {
                    if (clones[i] != null) Object.DestroyImmediate(clones[i].gameObject);
                }

                if (prefabGo != null) Object.DestroyImmediate(prefabGo);
            }
        }

        [Test]
        public void BindMonoFactory_WithNullOriginal_ShouldThrowArgumentNullException()
        {
            var builder = new ContainerBuilder();
            Action act = () => builder.BindMonoFactory<TestMonoBehaviour, TestMonoFactory>(null);
            act.Should().Throw<ArgumentNullException>();
        }
    }
}