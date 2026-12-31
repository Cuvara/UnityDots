using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Cuvara.DOTS.Configuration;
using Cuvara.Netcode.Snapshot;
using Cuvara.Netcode.View;
using Unity.Collections;
using UnityEngine;

namespace Cuvara.DOTS.Netcode
{
    /// <summary>
    /// <c>IEntityView</c> over ECS: replicated ids become entities carrying
    /// <see cref="NetworkEntity"/>, a <c>LocalTransform</c> and a view request, and the package's
    /// existing view pipeline turns those into GameObjects.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Enqueues; it does not write components.</b> Every call appends to a queue that
    /// <c>NetworkViewCommandSystem</c> drains inside <see cref="Groups.NetcodeSystemGroup"/>. Three
    /// reasons, in order of how much they matter:
    /// </para>
    /// <list type="number">
    /// <item><description>
    /// <b>Thread affinity.</b> <c>WorldViewBinder.Tick</c> is called by the consumer, and the
    /// netcode's own guidance is to drive world state from the thread that consumes the socket —
    /// which is not necessarily Unity's main thread. <c>EntityManager</c> writes from another thread
    /// are undefined behaviour, not an exception. A queue is the only shape that makes the seam safe
    /// no matter where the consumer ticks it; the reference implementation is main-thread-only and
    /// does not say so.
    /// </description></item>
    /// <item><description>
    /// <b>Structural changes belong at a declared point in the frame.</b> Creating and destroying
    /// entities is a sync point. Done from the caller it lands wherever the caller happens to run —
    /// possibly mid-<c>SimulationSystemGroup</c>, completing every job in flight. Drained in
    /// <see cref="Groups.NetcodeSystemGroup"/> it lands where this package already declares that
    /// "wire traffic reaches the world", which is what that group was created for and why it shipped
    /// empty in 0.6.
    /// </description></item>
    /// <item><description>
    /// <b>Ordering.</b> One FIFO preserves spawn → state → despawn per id and between ids. Direct
    /// writes interleaved with anything queued would not.
    /// </description></item>
    /// </list>
    /// <para>
    /// <b>The queue does not cost a frame of view latency.</b> <c>NetcodeSystemGroup</c> sits in
    /// <c>InitializationSystemGroup</c>, so a drain runs before <c>SimulationSystemGroup</c> and
    /// therefore before <c>TransformSystemGroup</c> computes <c>LocalToWorld</c>, and long before
    /// <c>PresentationSystemGroup</c> runs <c>ViewSystemGroup</c>. A snapshot enqueued before frame
    /// N's initialization becomes an entity, a transform, a view and a positioned view all within
    /// frame N. Writing directly from the caller cannot beat that and can lose to it: a direct write
    /// landing after <c>TransformSystemGroup</c> has already run gets its <c>LocalToWorld</c> a frame
    /// late, so its view spawns at a stale position. The queue's real exposure is the other end —
    /// a snapshot arriving after frame N's initialization waits for frame N+1, at most one frame,
    /// which is exactly the same wait a direct write would face at the transform stage.
    /// </para>
    /// <para>
    /// <b>One caller thread, whichever one that is — and it is enforced.</b> The three
    /// <c>IEntityView</c> methods share unsynchronised bookkeeping (<c>_live</c>, the config-index
    /// cache) and must be called from a single thread; <c>WorldViewBinder</c> is not thread-safe
    /// either and is the only thing that calls them. The first call after construction or after
    /// <see cref="BeginGeneration"/> latches the calling thread as the <i>producer</i>; a call from
    /// any other thread throws <see cref="InvalidOperationException"/> rather than racing the
    /// <c>HashSet</c>. The <see cref="System.Collections.Concurrent.ConcurrentQueue{T}"/> protects
    /// only itself — it is the one structure that crosses to the drain's thread, and it is the only
    /// one that has to. The <i>consumer</i> is <c>NetworkViewCommandSystem</c>, on the world's main
    /// thread, and nothing else may dequeue.
    /// </para>
    /// <para>
    /// <b>Generations: a reset is a boundary, not a burst of despawns.</b>
    /// <see cref="BeginGeneration"/> forgets every live id, bumps <see cref="Generation"/> and
    /// enqueues a single reset command. Every command carries the generation it was enqueued under;
    /// the drain drops any command older than the view's current generation and, on the reset,
    /// tears down every mirror of the previous one before applying anything new. Data from the old
    /// session that was still queued — or that a stale producer enqueues afterwards under the old
    /// stamp — therefore cannot respawn an old entity. <c>WorldViewBinder.Reset</c> alone cannot
    /// give this guarantee: it enqueues despawns that are applied in order, so a state queued behind
    /// them would still resurrect the id for a frame.
    /// </para>
    /// <para>
    /// <b>Not thread-safe against a catalog rebuild.</b> Archetype names are resolved to config
    /// indices here, at enqueue time, by reading <see cref="ViewConfigCatalog"/>. That is a
    /// dictionary read with no Unity API in it, so it is legal off the main thread — but
    /// <c>ViewConfigCatalog.Build</c> mutates the same dictionary and already documents that it is
    /// only safe between frames. Rebuilding the catalog while a socket thread is enqueueing breaks
    /// that; the consumer owns the sequencing.
    /// </para>
    /// <para>
    /// <b>Height: two SetState overloads, one state per update.</b> This view implements
    /// <c>IEntityStateView</c>, so <c>WorldViewBinder</c> calls <c>IEntityView.SetState</c> and then
    /// <c>IEntityStateView.SetState</c> with the same values plus the server's height. The call with
    /// the height owns the state. Once it has been called, the planar call enqueues nothing, so each
    /// update reaches the drain as one state command and is never flattened to z = 0 between the two
    /// calls. A caller that uses only <c>IEntityView</c> never makes the call with the height, so its
    /// planar calls keep placing the mirror at height 0, as before height existed. This is the rule
    /// netcode's own <c>GameObjectEntityView</c> follows. Two consequences: the binder's FIRST update
    /// still enqueues two states (the planar one arrives before this view knows a binder drives it;
    /// the second wins inside the same drain, so nothing is drawn flat), and a caller that has made
    /// one call with a height cannot later drive this view with planar calls alone.
    /// </para>
    /// </remarks>
    public sealed class DotsEntityView : IEntityView, IEntityStateView, IEntityPoseView
    {
        private readonly ConcurrentQueue<NetworkViewCommand> _commands = new ConcurrentQueue<NetworkViewCommand>();

        /// <summary>
        /// Game events awaiting a drain. A SECOND queue rather than another
        /// <see cref="NetworkViewCommandKind"/>, and the reason is ordering: the command queue's
        /// whole guarantee is that spawn precedes state precedes despawn for one entity, and an
        /// event is not part of that sequence — it names up to two entities and has no position in
        /// either one's lifecycle. Sharing the lane would force an event to wait behind commands it
        /// has nothing to do with, and would make "the event about an entity that has not spawned
        /// yet" an ordering bug rather than the ordinary case it is.
        /// </summary>
        private readonly ConcurrentQueue<PendingNetworkGameEvent> _events =
            new ConcurrentQueue<PendingNetworkGameEvent>();

        private int _eventsDropped;
        private readonly HashSet<string> _live = new HashSet<string>();
        private readonly Dictionary<string, int> _configIndexById = new Dictionary<string, int>();
        private readonly NetworkIngestionMetrics _metrics = new NetworkIngestionMetrics();
        private readonly int _backlogWarningThreshold;

        /// <summary>Current session generation; starts at 1 and only ever grows.</summary>
        private int _generation = 1;

        /// <summary>Enqueued minus dequeued, kept here because <c>ConcurrentQueue.Count</c> is not O(1) everywhere.</summary>
        private int _pending;

        /// <summary>Managed thread id latched by the first producer call; 0 while unlatched.</summary>
        private int _producerThreadId;

        private bool _backlogWarned;

        /// <summary>
        /// True once <c>IEntityStateView.SetState</c> has been called. From then on the planar
        /// <c>IEntityView.SetState</c> leaves the state to the call with the height; see the class
        /// remarks. Read and written on the producer thread only. Not reset by
        /// <see cref="BeginGeneration"/>: the caller that drove this view with heights still does.
        /// </summary>
        private bool _receivesHeight;

        /// <summary>
        /// Catalog version the cached indices were resolved against. A rebuild bumps the catalog's
        /// version and the cache is dropped on the next resolve, so a stale index is never used to
        /// read a key out of the new table.
        /// </summary>
        private int _configIndexVersion;
        private readonly HashSet<string> _unresolvedArchetypes = new HashSet<string>();

        private readonly INetworkArchetypeResolver _resolver;
        private readonly IMinimapCategoryResolver _minimap;
        private readonly ViewConfigCatalog _catalog;
        private readonly SnapshotSpaceMapping _mapping;
        private readonly bool _writeHealth;

        /// <param name="catalog">
        /// The session's built catalog. Archetype names resolve against it, and the resulting index
        /// and view key are carried on the command so the drain needs no managed lookup.
        /// </param>
        /// <param name="resolver">
        /// Decides the archetype from the server's entity kind. See
        /// <see cref="TypeArchetypeResolver"/> for the built-in implementation.
        /// </param>
        /// <param name="mapping">
        /// Where the server's plane, and its height axis, live in the client's world. Defaults to
        /// <see cref="SnapshotSpaceMapping.XZPlane"/> when left at <c>default</c>, because a
        /// zero mapping collapses the world onto the origin and reads as a networking fault.
        /// </param>
        /// <param name="writeHealth">
        /// Also mirror the wire's hp into <see cref="Cuvara.DOTS.Simulation.Health"/>. <b>Off by
        /// default.</b> <c>Health</c> means "destroy at zero" in this package, so turning this on
        /// lets a client-side system destroy the mirror of an entity the server still lists — see
        /// <see cref="NetworkEntityState"/>. <see cref="NetworkEntityState"/> is written either way.
        /// </param>
        /// <param name="lifecycle">
        /// Where <see cref="NetworkEntitySpawned"/> / <see cref="NetworkEntityDespawned"/> are
        /// delivered. Null creates a private one, reachable through <see cref="Lifecycle"/>. Pass the
        /// container's instance when <c>Cuvara.DOTS.DI</c> registered one, so MessagePipe forwarding
        /// and direct subscribers see the same events.
        /// </param>
        /// <param name="backlogWarningThreshold">
        /// Pending-command count at which one warning per generation is logged. Diagnostics only —
        /// the queue is not bounded and nothing is dropped; see <see cref="NetworkIngestionMetrics"/>
        /// for why bounding waits on measurements. Non-positive disables the warning.
        /// </param>
        /// <param name="minimap">
        /// Which replicated kinds appear on the minimap and as what category; the drain puts a
        /// <c>MinimapMarker</c> on each mirror it says yes to. Null keeps every mirror off the map.
        /// Because only mirrors are marked, the map can never show an entity the server did not
        /// replicate. Rendering needs <c>MinimapBootstrap.Install</c> as well.
        /// </param>
        public DotsEntityView(
            ViewConfigCatalog catalog,
            INetworkArchetypeResolver resolver,
            SnapshotSpaceMapping mapping = default,
            bool writeHealth = false,
            NetworkEntityLifecycle lifecycle = null,
            int backlogWarningThreshold = 4096,
            IMinimapCategoryResolver minimap = null)
        {
            _backlogWarningThreshold = backlogWarningThreshold;
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _minimap = minimap;
            _mapping = mapping.IsPopulated ? mapping : SnapshotSpaceMapping.XZPlane;
            _writeHealth = writeHealth;
            Lifecycle = lifecycle ?? new NetworkEntityLifecycle();
        }

        /// <summary>
        /// Network presence events for this session. Published by the drain, on the drain's thread,
        /// exactly once per spawn and once per despawn of each id. See
        /// <see cref="NetworkEntityLifecycle"/> for ordering, error isolation and teardown.
        /// </summary>
        public NetworkEntityLifecycle Lifecycle { get; }

        /// <summary>Ids this view believes are present. Counts enqueues, not applied entities.</summary>
        public int Count => _live.Count;

        /// <summary>Commands enqueued and not yet drained. Diagnostics; zero every frame in health.</summary>
        public int PendingCommands => Volatile.Read(ref _pending);

        /// <summary>
        /// The session generation new commands are stamped with. Bumped by <see cref="BeginGeneration"/>.
        /// Read by the drain to drop stale commands and by the prediction driver to reset its ack
        /// tick across a reconnect.
        /// </summary>
        public int Generation => Volatile.Read(ref _generation);

        /// <summary>Queue and drain counters. See <see cref="NetworkIngestionMetrics"/>.</summary>
        public NetworkIngestionMetrics Metrics => _metrics;

        /// <summary>Managed thread id the producer latched to, or 0 while no call has been made in this generation.</summary>
        public int ProducerThreadId => Volatile.Read(ref _producerThreadId);

        /// <summary>Pending-command count that logs the once-per-generation backlog warning; non-positive disables it.</summary>
        public int BacklogWarningThreshold => _backlogWarningThreshold;

        /// <summary>Where the server's plane lands in the client's world.</summary>
        public SnapshotSpaceMapping Mapping => _mapping;

        /// <summary>True when the wire's hp is also written to <c>Health</c>.</summary>
        public bool WritesHealth => _writeHealth;

        public void Spawn(string id, bool isLocal, string type)
        {
            EnsureProducerThread();
            if (string.IsNullOrEmpty(id)) return;

            if (!_live.Add(id)) return;

            var descriptor = new NetworkEntityDescriptor(id, type, isLocal);

            if (!TryResolveConfig(descriptor, out var index, out var key))
            {
                // Resolution failed loudly already — either the resolver refused the kind, or the
                // archetype it named is not in the catalog. Left out of _live so a later snapshot
                // with a working catalog can still spawn it.
                _live.Remove(id);
                return;
            }

            var wireId = default(FixedString64Bytes);
            if (wireId.CopyFromTruncated(id) != CopyError.None)
            {
                // Truncating would produce an id that mis-targets rather than one that fails, so
                // this entity is refused instead. 61 bytes comfortably holds a Nakama UUID.
                Debug.LogError($"[Cuvara.DOTS] Replicated id '{id}' exceeds 61 bytes and cannot be presented.");
                _live.Remove(id);
                return;
            }

            // Truncated rather than refused, unlike the id: this copy is a convenience field for
            // consumer queries, and resolution already ran on the full managed string above, so a
            // long kind still reached the right archetype.
            var wireType = default(FixedString32Bytes);
            wireType.CopyFromTruncated(descriptor.Type);

            // Resolved here, on the caller's thread, like the archetype: the drain must not call
            // consumer code. -1 is "not on the map".
            var minimapCategory = -1;
            if (_minimap != null && _minimap.TryResolve(in descriptor, out var category)) minimapCategory = category;

            Enqueue(new NetworkViewCommand
            {
                Kind = NetworkViewCommandKind.Spawn,
                Id = wireId,
                Type = wireType,
                IsLocal = isLocal,
                ConfigIndex = index,
                ConfigVersion = _catalog.Version,
                ViewKey = key,
                MinimapCategory = minimapCategory,
            });
        }

        public void Despawn(string id)
        {
            EnsureProducerThread();
            if (string.IsNullOrEmpty(id)) return;

            if (!_live.Remove(id)) return;

            _configIndexById.Remove(id);

            var wireId = default(FixedString64Bytes);
            if (wireId.CopyFromTruncated(id) != CopyError.None) return;

            Enqueue(new NetworkViewCommand
            {
                Kind = NetworkViewCommandKind.Despawn,
                Id = wireId,
            });
        }

        /// <summary>
        /// Latest state for an already-spawned id, on the plane (height 0). Ignored once this view
        /// has received <see cref="SetState(string, float, float, float, int, int)"/>, which carries
        /// the same state with the height; see the class remarks.
        /// </summary>
        public void SetState(string id, float x, float y, int hp, int maxHp)
        {
            EnsureProducerThread();
            if (_receivesHeight) return;

            EnqueueState(id, x, y, 0f, hp, maxHp, tick: 0L, receiveTimeSeconds: 0.0);
        }

        /// <summary>
        /// Latest state for an already-spawned id, with the height of its feet. The
        /// <c>IEntityStateView</c> call <c>WorldViewBinder</c> makes right after
        /// <see cref="SetState(string, float, float, int, int)"/>; from the first such call on, it
        /// is the only one of the two that enqueues a state.
        /// </summary>
        /// <param name="id">The replicated id, already spawned.</param>
        /// <param name="x">Server-space x, verbatim off the wire.</param>
        /// <param name="y">Server-space y, verbatim off the wire.</param>
        /// <param name="z">
        /// Server-space height of the feet. The drain places it along
        /// <see cref="SnapshotSpaceMapping.Up"/>.
        /// </param>
        /// <param name="hp">Current hp.</param>
        /// <param name="maxHp">Maximum hp.</param>
        public void SetState(string id, float x, float y, float z, int hp, int maxHp)
        {
            EnsureProducerThread();
            _receivesHeight = true;

            EnqueueState(id, x, y, z, hp, maxHp, tick: 0L, receiveTimeSeconds: 0.0);
        }

        /// <summary>
        /// Latest authoritative state for an already-spawned id, <b>with the server tick it was
        /// true on</b> — so the mirror can be rendered by ECS interpolation instead of being
        /// teleported to each state as it lands.
        /// </summary>
        /// <param name="id">The replicated id, already spawned.</param>
        /// <param name="x">Server-space x, verbatim off the wire.</param>
        /// <param name="y">Server-space y, verbatim off the wire.</param>
        /// <param name="hp">Current hp. Never interpolated — a half-applied hit is not a state.</param>
        /// <param name="maxHp">Maximum hp.</param>
        /// <param name="tick">
        /// The server tick this state was true on, strictly increasing per id. Non-positive makes
        /// it an untimed state, written straight to the transform as
        /// <see cref="SetState(string, float, float, int, int)"/> writes one.
        /// </param>
        /// <param name="receiveTimeSeconds">
        /// Seconds on the caller's own monotonic clock when this state was received. Only the
        /// differences between successive values matter, so any epoch will do — but it must be the
        /// same clock every call, and it must be real time rather than a frame count.
        /// </param>
        /// <remarks>
        /// <para>
        /// <b>Not part of <c>IEntityView</c>, and it cannot be.</b> That interface is netcode's, it
        /// carries five arguments and no tick, and widening it would make every GameObject view in
        /// every consumer implement a method it has no use for. This is the DOTS adapter's own
        /// entry point, for a caller that has the tick in its hand — a snapshot handler reading
        /// <c>WorldState.Tick</c> — and is willing to say so.
        /// </para>
        /// <para>
        /// <b>Choosing between the two methods chooses which layer smooths the motion, and choosing
        /// both would smooth it twice.</b> <c>WorldViewBinder.Tick</c> evaluates its own
        /// interpolation and hands the result to <c>SetState</c>, so a view driven by the
        /// binder is already receiving a rendered position: buffering those and interpolating again
        /// would stack a second render delay on top of the first and make remote entities lag by
        /// twice <c>InterpolationConfig.TargetDelay</c>, smoothly and without any error to notice.
        /// The two paths are therefore mutually exclusive per entity, and the drain enforces it
        /// rather than trusting it — a state with a tick is buffered and the transform is left to
        /// <see cref="RemoteInterpolationSystem"/>; a state without one is written straight to the
        /// transform and the entity's sample buffer stays empty, so the job passes over it.
        /// </para>
        /// <para>
        /// The intended shape for a DOTS consumer that wants ECS-side interpolation is therefore:
        /// keep using <c>WorldViewBinder</c> for spawn/despawn reconciliation, and feed positions
        /// through this from the snapshot handler that already knows the tick. A consumer that does
        /// not care keeps calling nothing and gets 0.23.1's behaviour unchanged.
        /// </para>
        /// <para>
        /// Planar: the sample is buffered at height 0. Use the overload that takes <c>z</c> to
        /// interpolate a height as well.
        /// </para>
        /// </remarks>
        public void SetStateAtTick(string id, float x, float y, int hp, int maxHp, long tick, double receiveTimeSeconds)
        {
            EnsureProducerThread();
            EnqueueState(id, x, y, 0f, hp, maxHp, tick, receiveTimeSeconds);
        }

        /// <summary>
        /// As <see cref="SetStateAtTick(string, float, float, int, int, long, double)"/>, with the
        /// height of the entity's feet. The height is buffered with the sample, interpolated with
        /// x and y by <see cref="RemoteInterpolationSystem"/>, and placed along
        /// <see cref="SnapshotSpaceMapping.Up"/>. A non-positive tick writes it straight to the
        /// transform, as for x and y.
        /// </summary>
        /// <remarks>
        /// Independent of the binder's two <c>SetState</c> calls: this method neither sets nor
        /// reads the rule that silences the planar <c>SetState</c>.
        /// </remarks>
        public void SetStateAtTick(
            string id, float x, float y, float z, int hp, int maxHp, long tick, double receiveTimeSeconds)
        {
            EnsureProducerThread();
            EnqueueState(id, x, y, z, hp, maxHp, tick, receiveTimeSeconds);
        }

        /// <summary>
        /// The one state enqueue every <c>SetState</c> and <c>SetStateAtTick</c> reaches. The caller
        /// has already checked the producer thread.
        /// </summary>
        private void EnqueueState(
            string id, float x, float y, float z, int hp, int maxHp, long tick, double receiveTimeSeconds)
        {
            if (string.IsNullOrEmpty(id)) return;

            // A state for an id that was never spawned is dropped rather than spawning one. Spawn
            // carries the entity's kind and its isLocal flag; this carries neither, so an implicit
            // spawn would have to invent both — and inventing the kind is precisely the guessing
            // that netcode 0.4.0 removed from this layer.
            if (!_live.Contains(id)) return;

            var wireId = default(FixedString64Bytes);
            if (wireId.CopyFromTruncated(id) != CopyError.None) return;

            Enqueue(new NetworkViewCommand
            {
                Kind = NetworkViewCommandKind.State,
                Id = wireId,
                X = x,
                Y = y,
                Z = z,
                Hp = hp,
                MaxHp = maxHp,
                Tick = tick > 0L ? tick : 0L,
                ReceiveTime = receiveTimeSeconds,
            });
        }

        /// <summary>
        /// Facing, action and retrigger counter for an already-spawned id. Enqueue-only and
        /// callable from any thread, exactly like every other method here.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>Sent as its own command rather than folded into State.</b> The binder calls
        /// <c>SetPose</c> immediately after the matching <c>SetState</c>, including on the frames
        /// between snapshots where it re-sends an unchanged pose alongside an extrapolated
        /// position. Folding them would mean either inventing a pose for a state that has none, or
        /// dropping a pose that arrived without one — and both are decisions this layer has no
        /// business making. Two commands in a guaranteed order cost one extra queue entry.
        /// </para>
        /// <para>
        /// <b>The counter is carried verbatim, including zero.</b> Zero means "this server does not
        /// send one", and squashing it to the last non-zero value here would tell every consumer
        /// that an old server was retriggering when it was not.
        /// </para>
        /// </remarks>
        public void SetPose(
            string id, uint facingBrad, Shared.GameLogic.Components.EntityAction action, uint actionSeq)
        {
            if (id == null) return;

            // Same guard as SetState: a pose for something this view does not believe is alive is
            // dropped rather than resurrecting it.
            if (!_live.Contains(id)) return;

            var wireId = default(FixedString64Bytes);
            if (wireId.CopyFromTruncated(id) != CopyError.None) return;

            Enqueue(new NetworkViewCommand
            {
                Kind = NetworkViewCommandKind.Pose,
                Id = wireId,
                FacingBrad = facingBrad,
                Action = action,
                ActionSeq = actionSeq,
            });
        }

        /// <summary>
        /// Most events this view will hold between drains. Past it the OLDEST are discarded.
        /// </summary>
        /// <remarks>
        /// A client whose main thread has stalled would otherwise accumulate events without limit,
        /// and the oldest are the right ones to lose: a client catching up needs the recent world,
        /// and a damage number from four seconds ago has nobody left to inform.
        /// </remarks>
        public const int MaxQueuedEvents = 256;

        /// <summary>Events discarded because the queue was full. Diagnostics.</summary>
        public int EventsDropped => Volatile.Read(ref _eventsDropped);

        /// <summary>
        /// Hands this view one snapshot's events. Enqueue-only and callable from any thread, like
        /// every other method here.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>The host wires this, not the package.</b> Events arrive on the netcode session's
        /// <c>SnapshotReceived</c> callback as <c>ResolvedSnapshot.Events</c>, and this package
        /// deliberately does not reach for the session: it is handed an <c>IEntityView</c> and owns
        /// nothing above it. One line in the consumer's bootstrap connects them.
        /// </para>
        /// <para>
        /// <b>Call it once per snapshot.</b> Events are not state and are never re-sent; calling it
        /// twice with the same list shows a player a hit that happened twice.
        /// </para>
        /// </remarks>
        public void EnqueueGameEvents(IReadOnlyList<ResolvedGameEvent> events)
        {
            if (events == null) return;

            for (var i = 0; i < events.Count; i++)
            {
                var e = events[i];

                var pending = new PendingNetworkGameEvent
                {
                    Type = e.Type,
                    Amount = e.Amount,
                    AbilityId = e.AbilityId,
                    Flags = e.Flags,
                };

                // A participant whose id does not fit is carried with an EMPTY id rather than
                // dropped: the event still has a magnitude and a type, and an id this view cannot
                // represent is the same situation as one the server did not send.
                if (!string.IsNullOrEmpty(e.SourceId)) pending.SourceId.CopyFromTruncated(e.SourceId);
                if (!string.IsNullOrEmpty(e.TargetId)) pending.TargetId.CopyFromTruncated(e.TargetId);

                if (_events.Count >= MaxQueuedEvents)
                {
                    if (_events.TryDequeue(out _)) Interlocked.Increment(ref _eventsDropped);
                }

                _events.Enqueue(pending);
            }
        }

        /// <summary>Takes the next queued event, or false when there are none. Drain system only.</summary>
        public bool TryDequeueGameEvent(out PendingNetworkGameEvent pending) => _events.TryDequeue(out pending);

        /// <summary>
        /// Takes the next queued command. Called by the drain system, and by tests that want to
        /// observe what a call produced without standing up a <c>World</c>.
        /// </summary>
        /// <remarks>
        /// One at a time rather than draining into a list, because the drain system is an
        /// <c>ISystem</c> and cannot hold a managed <c>List</c> field — a per-frame list would be a
        /// per-frame allocation, and a <c>NativeList</c> would be a copy of a copy.
        /// </remarks>
        internal bool TryDequeue(out NetworkViewCommand command)
        {
            if (!_commands.TryDequeue(out command)) return false;
            Interlocked.Decrement(ref _pending);
            return true;
        }

        /// <summary>
        /// Starts a new session generation: forgets every live id, bumps <see cref="Generation"/>
        /// and enqueues one reset command. Call on reconnect or map transfer, <i>before</i> the new
        /// session's first snapshot is fed in.
        /// </summary>
        /// <returns>The new generation.</returns>
        /// <remarks>
        /// <para>
        /// What the drain does with it: every command still queued from the old generation is
        /// dropped unapplied (<see cref="NetworkIngestionMetrics.StaleCommandsDropped"/>), every
        /// mirror of the old generation is torn down with
        /// <see cref="NetworkDespawnReason.SessionReset"/>, and only then are the new generation's
        /// commands applied. Old entities therefore never flicker back for a frame, and a stale
        /// producer still holding the old <c>WorldViewBinder</c> cannot resurrect them either — its
        /// commands carry the old stamp.
        /// </para>
        /// <para>
        /// <b>Thread rule.</b> Must be called on the latched producer thread, or while no producer
        /// is latched. It re-opens the latch, so the new session may drive the view from a different
        /// thread — a reconnect that hands the socket to a new consumer thread is the normal case.
        /// </para>
        /// </remarks>
        public int BeginGeneration()
        {
            var current = Thread.CurrentThread.ManagedThreadId;
            var latched = Volatile.Read(ref _producerThreadId);
            if (latched != 0 && latched != current)
            {
                throw new InvalidOperationException(
                    $"DotsEntityView.BeginGeneration must run on the producer thread ({latched}); called from {current}.");
            }

            _live.Clear();
            _configIndexById.Clear();
            _backlogWarned = false;

            var generation = Interlocked.Increment(ref _generation);
            Enqueue(new NetworkViewCommand { Kind = NetworkViewCommandKind.Reset });

            // Re-open the latch last, after the reset is queued under the new generation: the next
            // producer call, from whatever thread, binds the new session.
            Volatile.Write(ref _producerThreadId, 0);
            return generation;
        }

        private void Enqueue(NetworkViewCommand command)
        {
            command.Generation = Volatile.Read(ref _generation);
            command.EnqueueTime = NetworkIngestionMetrics.Now;
            _commands.Enqueue(command);

            var pending = Interlocked.Increment(ref _pending);
            _metrics.NoteEnqueued(pending);

            if (_backlogWarningThreshold > 0 && pending >= _backlogWarningThreshold && !_backlogWarned)
            {
                _backlogWarned = true;
                Debug.LogWarning(
                    $"[Cuvara.DOTS] DotsEntityView has {pending} commands pending (threshold {_backlogWarningThreshold}). " +
                    "The drain is not running, or snapshots are outpacing frames. Nothing is dropped; this is reported once per generation.");
            }
        }

        /// <summary>
        /// Latches the first caller as the producer and refuses every other thread. Cheap: one
        /// volatile read on the steady-state path.
        /// </summary>
        private void EnsureProducerThread()
        {
            var current = Thread.CurrentThread.ManagedThreadId;
            var latched = Volatile.Read(ref _producerThreadId);
            if (latched == current) return;

            if (latched == 0)
            {
                latched = Interlocked.CompareExchange(ref _producerThreadId, current, 0);
                if (latched == 0 || latched == current) return;
            }

            throw new InvalidOperationException(
                $"DotsEntityView is driven from thread {latched}; this call came from thread {current}. " +
                "IEntityView calls must come from one thread — the one that ticks WorldViewBinder. " +
                "Call BeginGeneration on the producer thread to hand the view to a new one.");
        }

        /// <summary>
        /// Resolves this entity's archetype to a config index and view key, caching per id.
        /// </summary>
        /// <remarks>
        /// Cached because the resolver is consumer code and an entity's kind does not change over
        /// its lifetime — which is exactly why netcode passes the type at spawn rather than on every
        /// state. The cache is dropped on despawn so a re-entry into the AOI re-resolves.
        /// </remarks>
        private bool TryResolveConfig(in NetworkEntityDescriptor entity, out int index, out FixedString64Bytes key)
        {
            index = -1;
            key = default;

            if (_configIndexVersion != _catalog.Version)
            {
                _configIndexById.Clear();
                _configIndexVersion = _catalog.Version;
            }

            if (_configIndexById.TryGetValue(entity.Id, out index))
            {
                key = _catalog[index].ViewKey;
                return true;
            }

            if (!_resolver.TryResolve(entity, out var archetypeName) || string.IsNullOrEmpty(archetypeName))
            {
                // Not an error here: a resolver returning false is saying this entity is not
                // presentable, and it is the thing that knows why — TypeArchetypeResolver logs the
                // unmapped kind itself.
                return false;
            }

            index = _catalog.IndexOf(archetypeName);
            if (index < 0)
            {
                // Once per archetype name, not once per spawn — a missing archetype affects every
                // entity of that kind and would otherwise fill the console at snapshot rate.
                if (_unresolvedArchetypes.Add(archetypeName))
                {
                    Debug.LogError(
                        $"[Cuvara.DOTS] Archetype '{archetypeName}' is not in the view catalog; " +
                        "entities resolving to it will not be presented. Add it to the ViewArchetypeLibrary.");
                }

                return false;
            }

            _configIndexById[entity.Id] = index;
            key = _catalog[index].ViewKey;
            return true;
        }
    }
}
