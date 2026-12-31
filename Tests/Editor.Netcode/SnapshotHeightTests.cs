using Cuvara.DOTS.Configuration;
using Cuvara.DOTS.Groups;
using Cuvara.DOTS.Netcode;
using Cuvara.DOTS.Views;
using Cuvara.Netcode.Snapshot;
using Cuvara.Netcode.View;
using Cuvara.Netcode.World;
using NUnit.Framework;
using Unity.Collections;
using Unity.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.TestTools;

namespace Cuvara.DOTS.Tests.Netcode
{
    /// <summary>
    /// The server's height (Z) through the DOTS adapter: <c>IEntityStateView.SetState</c> reaching
    /// <c>LocalTransform</c> along the mapping's up axis, the planar path staying on the plane, and
    /// the binder's two <c>SetState</c> calls applying one state.
    /// </summary>
    /// <remarks>
    /// Height fails the quiet way every presentation field does: the wire carries it, the adapter
    /// accepts the call, and the mirror sits on the plane with no error anywhere. So every test here
    /// asserts on what a consumer reads from the entity, never on what was enqueued, except the one
    /// that is about how many states were enqueued.
    /// </remarks>
    public sealed class SnapshotHeightTests
    {
        private const string RemoteArchetype = "player-remote";
        private const string PlayerType = "player";
        private const string LocalId = "uuid-me";

        private World _world;
        private EntityManager _entityManager;
        private EntityViewRegistry _registry;
        private ViewConfigCatalog _catalog;
        private ViewArchetypeLibrary _library;
        private ViewConfig _config;
        private DotsEntityView _view;
        private bool _netcodeInstalled;
        private double _elapsed;

        [SetUp]
        public void SetUp()
        {
            _world = new World("Cuvara.DOTS.SnapshotHeightTests");
            _entityManager = _world.EntityManager;

            _registry = new EntityViewRegistry(new StubViewAssetProvider());
            DotsViewBootstrap.Install(_world, _registry);

            _config = ScriptableObject.CreateInstance<ViewConfig>();
            _config.Configure("player");
            _library = ScriptableObject.CreateInstance<ViewArchetypeLibrary>();
            _library.Configure(new ViewArchetypeLibrary.Entry { Name = RemoteArchetype, Config = _config });

            _catalog = new ViewConfigCatalog();
            _catalog.Build(_library);
            _catalog.Install(_world);

            _elapsed = 0.0;
            LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            if (_netcodeInstalled) DotsNetcodeBootstrap.Uninstall(_world);
            _netcodeInstalled = false;
            _catalog.Dispose();
            Object.DestroyImmediate(_library);
            Object.DestroyImmediate(_config);
            DotsViewBootstrap.Uninstall(_world);
            _world.Dispose();
        }

        /// <summary>Builds and installs the adapter. Each test picks its mapping.</summary>
        private void Install(SnapshotSpaceMapping mapping)
        {
            _view = new DotsEntityView(
                _catalog,
                new TypeArchetypeResolver(RemoteArchetype, null, new TypeArchetypeResolver.Rule(PlayerType, RemoteArchetype)),
                mapping);
            DotsNetcodeBootstrap.Install(_world, _view);
            _netcodeInstalled = true;
        }

        /// <summary>One rendered frame: stamp the delta, drain the wire, then present.</summary>
        private void Frame(float delta = 1f / 60f)
        {
            _elapsed += delta;
            _world.SetTime(new TimeData(_elapsed, delta));
            _world.GetExistingSystemManaged<NetcodeSystemGroup>().Update();
            _world.GetExistingSystemManaged<ViewSystemGroup>().Update();
        }

        private Entity Find(string id)
        {
            using var query = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<NetworkEntity>());
            using var entities = query.ToEntityArray(Allocator.Temp);
            var wanted = new FixedString64Bytes(id);
            for (var i = 0; i < entities.Length; i++)
            {
                if (_entityManager.GetComponentData<NetworkEntity>(entities[i]).Id.Equals(wanted)) return entities[i];
            }

            return Entity.Null;
        }

        private float3 PositionOf(string id) =>
            _entityManager.GetComponentData<LocalTransform>(Find(id)).Position;

        private uint AnchorSequenceOf(string id) =>
            _entityManager.GetComponentData<ReconciliationAnchor>(Find(id)).Sequence;

        private void Spawn(string id) => ((IEntityView)_view).Spawn(id, isLocal: false, type: PlayerType);

        /// <summary>The two calls <c>WorldViewBinder.Tick</c> makes per entity per update, in its order.</summary>
        private void BinderStyleState(string id, float x, float y, float z, int hp = 100)
        {
            ((IEntityView)_view).SetState(id, x, y, hp, 100);
            ((IEntityStateView)_view).SetState(id, x, y, z, hp, 100);
        }

        /// <summary>A local entity with a height, as the server would resolve it.</summary>
        private static ResolvedEntity LocalWithHeight(float x, float y, float z) =>
            new ResolvedEntity(
                new ResolvedEntity(LocalId, PlayerType, x, y, 100, 100),
                z, 0f, 0f, 0f, null, 0u, null, null, null, null);

        // ── The contract ─────────────────────────────────────────────────────────

        [Test]
        public void HeightReachesLocalTransform_OnUnityY_ForXZPlane()
        {
            Install(SnapshotSpaceMapping.XZPlane);
            Assert.That(_view, Is.InstanceOf<IEntityStateView>(),
                "the binder only hands a height to a view that implements IEntityStateView; " +
                "without it every entity is drawn on the plane with no error");

            Spawn("r1");
            ((IEntityStateView)_view).SetState("r1", 3f, 7f, 2.5f, 100, 100);
            Frame();

            // The axis netcode's GameObjectTransformSink puts the server's Z on, minus its pivot
            // lift, which this package keeps in ViewConfig.PositionOffset.
            Assert.AreEqual(new float3(3f, 2.5f, 7f), PositionOf("r1"));

            var entity = Find("r1");
            var world = _entityManager.GetComponentData<LocalToWorld>(entity).Position;
            Assert.AreEqual(new float3(3f, 2.5f, 7f), world, "LocalToWorld is composed in the drain too");

            var anchor = _entityManager.GetComponentData<ReconciliationAnchor>(entity);
            Assert.AreEqual(new float3(3f, 2.5f, 7f), anchor.Position, "the anchor's world position carries the height");
            Assert.AreEqual(new float2(3f, 7f), anchor.ServerPosition, "the prediction contract stays planar");
        }

        [Test]
        public void HeightReachesLocalTransform_OnMinusZ_ForXYPlane()
        {
            Install(SnapshotSpaceMapping.XYPlane);

            Spawn("r1");
            ((IEntityStateView)_view).SetState("r1", 3f, 7f, 2.5f, 100, 100);
            Frame();

            // XYPlane is XZPlane turned to face a 2D camera on -Z: height comes towards it.
            Assert.AreEqual(new float3(3f, 7f, -2.5f), PositionOf("r1"));
        }

        [Test]
        public void ThePlanarPath_StaysAtHeightZero()
        {
            // A caller driving the view without IEntityStateView, as every scripted sample does.
            Install(SnapshotSpaceMapping.XZPlane);

            Spawn("r1");
            ((IEntityView)_view).SetState("r1", 3f, 7f, 100, 100);
            Frame();

            Assert.AreEqual(new float3(3f, 0f, 7f), PositionOf("r1"));

            ((IEntityView)_view).SetState("r1", 4f, 8f, 90, 100);
            Frame();

            Assert.AreEqual(new float3(4f, 0f, 8f), PositionOf("r1"),
                "a view that never received a height keeps applying planar states");
            Assert.AreEqual(90, _entityManager.GetComponentData<NetworkEntityState>(Find("r1")).Hp);
        }

        [Test]
        public void TheBindersDoubleCall_AppliesTheStateOnce()
        {
            Install(SnapshotSpaceMapping.XZPlane);

            Spawn("r1");
            BinderStyleState("r1", 3f, 7f, 2.5f);
            Frame();

            // The first pair is the one the view cannot collapse: the planar call arrives before the
            // view knows a binder drives it. The second call wins inside the same drain.
            Assert.AreEqual(new float3(3f, 2.5f, 7f), PositionOf("r1"), "never drawn flat");

            var enqueuedBefore = _view.Metrics.Enqueued;
            var sequenceBefore = AnchorSequenceOf("r1");

            BinderStyleState("r1", 4f, 8f, 1.5f, hp: 80);

            Assert.AreEqual(1L, _view.Metrics.Enqueued - enqueuedBefore,
                "from the second update on, the planar call enqueues nothing");

            Frame();

            Assert.AreEqual(sequenceBefore + 1u, AnchorSequenceOf("r1"), "one state applied, not two");
            Assert.AreEqual(new float3(4f, 1.5f, 8f), PositionOf("r1"));
            Assert.AreEqual(80, _entityManager.GetComponentData<NetworkEntityState>(Find("r1")).Hp,
                "the call with the height carries the hp as well");
        }

        [Test]
        public void ABinderDrivenEntityWithHeight_EndsAtThatHeight()
        {
            Install(SnapshotSpaceMapping.XZPlane);

            // The real caller, not a stand-in for it. A local entity with no predictor is placed at
            // the newest server position, so the assertion does not depend on wall-clock time.
            var binder = new WorldViewBinder(_view);
            var state = new WorldState();

            state.Apply(new ResolvedSnapshot(1L, 0L, true, new[] { LocalWithHeight(3f, 7f, 2.5f) }, new string[0]));
            binder.Tick(state, LocalId);
            Frame();

            Assert.AreNotEqual(Entity.Null, Find(LocalId), "the binder spawned the mirror");
            Assert.AreEqual(new float3(3f, 2.5f, 7f), PositionOf(LocalId));

            var sequenceBefore = AnchorSequenceOf(LocalId);

            state.Apply(new ResolvedSnapshot(2L, 0L, true, new[] { LocalWithHeight(4f, 8f, 4f) }, new string[0]));
            binder.Tick(state, LocalId);
            Frame();

            Assert.AreEqual(new float3(4f, 4f, 8f), PositionOf(LocalId), "the jump's apex, not the plane");
            Assert.AreEqual(sequenceBefore + 1u, AnchorSequenceOf(LocalId),
                "one binder update is one applied state");
        }

        [Test]
        public void ATickedStateWithHeight_IsBufferedAndRenderedAtThatHeight()
        {
            Install(SnapshotSpaceMapping.XZPlane);

            // One sample is held at rather than extrapolated from (RemoteInterpolationTests), so the
            // rendered position is the sample's own, height included.
            Spawn("r1");
            _view.SetStateAtTick("r1", 2f, 3f, 1.5f, 100, 100, tick: 5, receiveTimeSeconds: 0.0);

            for (var i = 0; i < 5; i++) Frame();

            var samples = _entityManager.GetBuffer<SnapshotSample>(Find("r1"));
            Assert.AreEqual(1, samples.Length);
            Assert.AreEqual(1.5f, samples[0].Value.Z, "the height is buffered with the sample");
            Assert.AreEqual(new float3(2f, 1.5f, 3f), PositionOf("r1"));
            Assert.IsTrue(_entityManager.GetComponentData<InterpolationState>(Find("r1")).HasRendered);
        }

        // ── The mapping ──────────────────────────────────────────────────────────

        [Test]
        public void Mapping_ThreeArgumentConstructor_DerivesUpFromThePlane()
        {
            // Source compatibility, and no silent drop of the height for an existing custom mapping:
            // the derived axis is the one the presets use.
            var xz = new SnapshotSpaceMapping(new float3(1f, 0f, 0f), new float3(0f, 0f, 1f), float3.zero);
            var xy = new SnapshotSpaceMapping(new float3(1f, 0f, 0f), new float3(0f, 1f, 0f), float3.zero);

            Assert.AreEqual(SnapshotSpaceMapping.XZPlane.Up, xz.Up);
            Assert.AreEqual(SnapshotSpaceMapping.XYPlane.Up, xy.Up);
            Assert.AreEqual(new float3(3f, 0f, 7f), xz.ToWorld(3f, 7f), "the planar overload is unchanged");
            Assert.AreEqual(xz.ToWorld(3f, 7f), xz.ToWorld(3f, 7f, 0f), "z = 0 is the plane");
        }
    }
}
