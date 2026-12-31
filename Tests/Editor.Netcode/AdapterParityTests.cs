using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Cuvara.DOTS.Configuration;
using Cuvara.DOTS.Groups;
using Cuvara.DOTS.Netcode;
using Cuvara.DOTS.Provisioning;
using Cuvara.DOTS.Views;
using Cuvara.Netcode.GameObjects;
using Cuvara.Netcode.GameObjects.Entities;
using Cuvara.Netcode.GameObjects.Pooling;
using Cuvara.Netcode.Presentation.Animation;
using Cuvara.Netcode.Protocol.Messages;
using Cuvara.Netcode.Snapshot;
using Cuvara.Netcode.View;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using DotsEntityTag = Cuvara.DOTS.Netcode.NetworkEntity;
using GoEntity = Cuvara.Netcode.GameObjects.Entities.NetworkEntity;
using NcWorldState = Cuvara.Netcode.World.WorldState;
using SimAction = Shared.GameLogic.Components.EntityAction;

namespace Cuvara.DOTS.Tests.Netcode
{
    /// <summary>
    /// G13: one scripted snapshot stream through BOTH presentation adapters of Netcode 0.58 — the
    /// GameObject adapter (<c>Cuvara.Netcode.GameObjects</c>) and the DOTS adapter
    /// (<see cref="DotsEntityView"/> over <c>NetcodeSystemGroup</c> and <c>ViewSystemGroup</c>) —
    /// with the state each one ends up holding compared field by field after every frame.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Why this exists.</b> Every field the wire carries crosses an interface that the two
    /// adapters implement separately. A field wired into one adapter and not the other fails in
    /// the quietest way there is: the server sends it, the binder hands it over, one client shows
    /// it and the other shows the default, and no exception or assertion anywhere says so. The
    /// DOTS adapter shipped for a release without <c>IEntityStateView</c>, so it dropped the height
    /// of every entity while the GameObject adapter drew it. A per-adapter test cannot see that —
    /// each adapter's own tests agree with the adapter. Only a comparison can.
    /// </para>
    /// <para>
    /// <b>What is real.</b> Each adapter is wired the way a client wires it: a
    /// <see cref="WorldViewBinder"/> over a <see cref="NcWorldState"/>, driven by one shared
    /// deterministic <see cref="IViewClock"/>. The GameObject side is
    /// <see cref="NetworkEntityViews"/> over a <see cref="GameObjectViewPool"/>, a
    /// <see cref="NetworkEntityRegistry"/> and a <see cref="GameObjectTransformSink"/>, with game
    /// events through <see cref="GameEventRouter"/> and animation through the
    /// <see cref="ActionRetriggerTracker"/> that <see cref="NetworkAnimatorBridge"/> wraps (the
    /// bridge needs <c>OnEnable</c>, which Edit Mode does not run). The DOTS side is <see cref="DotsEntityView"/> and
    /// <see cref="DotsNetcodeBootstrap"/>, with events from the <see cref="NetworkGameEvent"/>
    /// buffer and animation through <c>EntityPoseViewSystem</c> calling the
    /// <see cref="IEntityAnimationReceiver"/> on the entity's view. Two binders and two worlds
    /// rather than one binder with a tee: each adapter sees exactly the call sequence production
    /// gives it, including which optional interfaces it implements.
    /// </para>
    /// <para>
    /// <b>The height expectation has no switch.</b> The comparison asserts <c>z</c> like every
    /// other field. Against a DOTS adapter that does not implement <c>IEntityStateView</c> that is
    /// red, on the height fields only — and that is the point of the test.
    /// </para>
    /// <para>
    /// <b>Where the two adapters expose different shapes</b> the comparison normalises, and says
    /// so where it does: the GameObject adapter hands an entity its events one at a time with a
    /// role; the DOTS adapter exposes one buffer of events naming up to two entities. The harness
    /// derives the per-entity list from the buffer by the rule the router documents (the target
    /// first, then the source, and an entity that hit itself is the target only).
    /// </para>
    /// </remarks>
    public sealed class AdapterParityTests
    {
        /// <summary>Which adapter a fault is injected into.</summary>
        public enum ParityAdapter
        {
            GameObject,
            Dots,
        }

        // ── Main parity: every field, no switch ──────────────────────────────────

        [Test]
        public void TheAdaptersAgreeOnEveryField()
        {
            using var rig = new ParityRig(AdapterFault.None, AdapterFault.None);
            var run = rig.Play(ParityScript.Build());

            Assert.That(run.Mismatches, Is.Empty, Describe(run.Mismatches));
        }

        [Test]
        public void TheAdaptersAgreeOnPlanarPosition()
        {
            AssertNoMismatchesIn(ParityGroup.Position);
        }

        /// <summary>
        /// The height of an entity — server <c>z</c>, which lands on Unity's up axis. This is the
        /// group that is red while the DOTS adapter does not receive the height.
        /// </summary>
        [Test]
        public void TheAdaptersAgreeOnHeight()
        {
            AssertNoMismatchesIn(ParityGroup.Height);
        }

        [Test]
        public void TheAdaptersAgreeOnHealth()
        {
            AssertNoMismatchesIn(ParityGroup.Health);
        }

        [Test]
        public void TheAdaptersAgreeOnActionAndAnimation()
        {
            AssertNoMismatchesIn(ParityGroup.Action);
        }

        [Test]
        public void TheAdaptersAgreeOnGameEvents()
        {
            AssertNoMismatchesIn(ParityGroup.Events);
        }

        [Test]
        public void TheAdaptersAgreeOnWhichEntitiesExist()
        {
            AssertNoMismatchesIn(ParityGroup.Presence);
        }

        private static void AssertNoMismatchesIn(ParityGroup group)
        {
            using var rig = new ParityRig(AdapterFault.None, AdapterFault.None);
            var run = rig.Play(ParityScript.Build());

            var inGroup = run.Mismatches.FindAll(m => m.Group == group);
            Assert.That(inGroup, Is.Empty, Describe(inGroup));
        }

        // ── The script is not vacuous ────────────────────────────────────────────

        /// <summary>
        /// A comparison of two empty states passes. This pins what the GameObject adapter ends up
        /// holding for the script to values worked out from the script by hand, so "the adapters
        /// agree" cannot mean "both are blank". It reads the GameObject side only, so it stays
        /// green while the DOTS side is being fixed.
        /// </summary>
        [Test]
        public void TheScriptDrivesRealStateThroughTheGameObjectAdapter()
        {
            using var rig = new ParityRig(AdapterFault.None, AdapterFault.None);
            var run = rig.Play(ParityScript.Build());

            var last = run.GoFrames[run.GoFrames.Count - 1];

            // The local entity renders at the newest received position, so its end state is exact.
            var local = last[ParityScript.LocalId];
            Assert.That(local.Present, Is.True);
            Assert.That(local.ServerX, Is.EqualTo(3.5f).Within(1e-4f));
            Assert.That(local.ServerY, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(local.ServerZ, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(local.WorldX, Is.EqualTo(3.5f).Within(1e-4f));
            Assert.That(local.WorldY, Is.EqualTo(0.5f).Within(1e-4f), "server z is Unity up");
            Assert.That(local.WorldZ, Is.EqualTo(4f).Within(1e-4f), "server y is Unity z");
            Assert.That(local.Hp, Is.EqualTo(77));
            Assert.That(local.MaxHp, Is.EqualTo(100));
            Assert.That(local.Action, Is.EqualTo(SimAction.Moving));
            Assert.That(local.ActionSeq, Is.EqualTo(5u));

            Assert.That(last["ally-1"].Present, Is.True);
            Assert.That(last["ally-1"].Hp, Is.Zero);
            Assert.That(last["ally-1"].Action, Is.EqualTo(SimAction.Dead));
            Assert.That(last["mob-1"].Present, Is.False, "the script despawns it");

            // Height really moves: some frame holds a non-zero server z that is not just the first.
            var sawHeight = false;
            for (var i = 0; i < run.GoFrames.Count; i++)
            {
                if (Math.Abs(run.GoFrames[i][ParityScript.LocalId].ServerZ) > 0.01f) sawHeight = true;
            }

            Assert.That(sawHeight, Is.True);

            // The animation seam: a repeated action with a bumped counter is a retrigger, a zero
            // counter and an unchanged action are not reported at all.
            Assert.That(local.Calls, Is.EqualTo(new[]
            {
                new ParityAction(SimAction.Idle, false),
                new ParityAction(SimAction.Moving, false),
                new ParityAction(SimAction.Attacking, false),
                new ParityAction(SimAction.Attacking, true),
                new ParityAction(SimAction.Moving, false),
            }));

            // Events, per entity, in the order they arrived: the target before the source, a self
            // hit once as the target, an unknown participant delivered to the one that exists.
            Assert.That(last["mob-1"].Events, Is.EqualTo(new[]
            {
                new ParityEvent(GameEventType.Damage, 10, ParityRole.Target, "local-1", "mob-1", 5u, GameEventFlags.None),
                new ParityEvent(GameEventType.Damage, 40, ParityRole.Source, "mob-1", "local-1", 0u, GameEventFlags.None),
                new ParityEvent(GameEventType.Damage, 5, ParityRole.Target, "mob-1", "mob-1", 0u, GameEventFlags.None),
            }));
            Assert.That(last["ally-1"].Events, Is.EqualTo(new[]
            {
                new ParityEvent(GameEventType.Damage, 7, ParityRole.Target, "ghost-outside-aoi", "ally-1", 0u, GameEventFlags.None),
                new ParityEvent(GameEventType.Heal, 12, ParityRole.Source, "ally-1", "local-1", 0u, GameEventFlags.None),
                new ParityEvent(GameEventType.Damage, 73, ParityRole.Target, "local-1", "ally-1", 0u, GameEventFlags.Critical),
            }));
            Assert.That(local.Events, Has.Count.EqualTo(7));
        }

        // ── Red proof: a field wired in one adapter only is caught, and named ────

        /// <summary>
        /// A position shifted on the way into ONE adapter. The diff must name the planar fields and
        /// nothing outside the position group other than the height group, which is separately
        /// red while the DOTS adapter is not given the height.
        /// </summary>
        [Test]
        public void APositionFaultInOneAdapterIsReportedAsPosition([Values] ParityAdapter faulty)
        {
            var run = PlayWithFault(faulty, AdapterFault.ShiftX(1f));

            AssertFaultNamed(run, ParityGroup.Position, "ServerX", "WorldX");
        }

        /// <summary>Health zeroed on the way into ONE adapter.</summary>
        [Test]
        public void AHealthFaultInOneAdapterIsReportedAsHealth([Values] ParityAdapter faulty)
        {
            var run = PlayWithFault(faulty, AdapterFault.ZeroHealth());

            AssertFaultNamed(run, ParityGroup.Health, "Hp");
        }

        /// <summary>
        /// The retrigger counter dropped on the way into ONE adapter — the exact shape of the
        /// failure the counter's own tests were written for: the action is right, the pose is
        /// right, and a repeated swing never animates.
        /// </summary>
        [Test]
        public void AnActionFaultInOneAdapterIsReportedAsAction([Values] ParityAdapter faulty)
        {
            var run = PlayWithFault(faulty, AdapterFault.DropActionSeq());

            AssertFaultNamed(run, ParityGroup.Action, "ActionSeq", "AnimationCalls");
        }

        /// <summary>Game events never reaching ONE adapter.</summary>
        [Test]
        public void AnEventFaultInOneAdapterIsReportedAsEvents([Values] ParityAdapter faulty)
        {
            var run = PlayWithFault(faulty, AdapterFault.DropEvents());

            AssertFaultNamed(run, ParityGroup.Events, "GameEvents");
        }

        /// <summary>
        /// The diff is what turns a mismatch into a sentence a person can act on: which field,
        /// which entity, which frame, and what each adapter held.
        /// </summary>
        [Test]
        public void ADiffNamesTheFieldTheEntityTheFrameAndBothValues()
        {
            var go = new Dictionary<string, ParityEntity> { ["e1"] = StateOf("e1", hp: 90) };
            var dots = new Dictionary<string, ParityEntity> { ["e1"] = StateOf("e1", hp: 0) };

            var mismatches = ParityDiff.Compare("f7", go, dots);

            Assert.That(mismatches, Has.Count.EqualTo(1));
            Assert.That(mismatches[0].Field, Is.EqualTo("Hp"));
            Assert.That(mismatches[0].Id, Is.EqualTo("e1"));
            Assert.That(mismatches[0].Frame, Is.EqualTo("f7"));
            Assert.That(mismatches[0].GoValue, Is.EqualTo("90"));
            Assert.That(mismatches[0].DotsValue, Is.EqualTo("0"));
            Assert.That(mismatches[0].ToString(), Does.Contain("Hp").And.Contain("e1").And.Contain("f7"));
        }

        [Test]
        public void ADiffOfIdenticalStatesIsEmpty()
        {
            var go = new Dictionary<string, ParityEntity> { ["e1"] = StateOf("e1", hp: 90) };
            var dots = new Dictionary<string, ParityEntity> { ["e1"] = StateOf("e1", hp: 90) };

            Assert.That(ParityDiff.Compare("f0", go, dots), Is.Empty);
        }

        private static ParityEntity StateOf(string id, int hp)
        {
            return new ParityEntity
            {
                Id = id,
                Present = true,
                Hp = hp,
                MaxHp = 100,
                Calls = new List<ParityAction>(),
                Events = new List<ParityEvent>(),
            };
        }

        private static ParityRun PlayWithFault(ParityAdapter faulty, AdapterFault fault)
        {
            var go = faulty == ParityAdapter.GameObject ? fault : AdapterFault.None;
            var dots = faulty == ParityAdapter.Dots ? fault : AdapterFault.None;

            using var rig = new ParityRig(go, dots);
            return rig.Play(ParityScript.Build());
        }

        /// <summary>
        /// The faulty stream must produce mismatches in the faulted group, naming the expected
        /// fields, and in no other group — except height, which is reported on every run until the
        /// DOTS adapter is given it, fault or no fault.
        /// </summary>
        private static void AssertFaultNamed(ParityRun run, ParityGroup expected, params string[] expectedFields)
        {
            var inGroup = run.Mismatches.FindAll(m => m.Group == expected);
            Assert.That(inGroup, Is.Not.Empty,
                $"a fault in the {expected} group went unreported\n{Describe(run.Mismatches)}");

            foreach (var field in expectedFields)
            {
                Assert.That(inGroup.Exists(m => m.Field == field), Is.True,
                    $"no mismatch names field '{field}'\n{Describe(run.Mismatches)}");
            }

            var stray = run.Mismatches.FindAll(m => m.Group != expected && m.Group != ParityGroup.Height);
            Assert.That(stray, Is.Empty,
                $"the fault leaked into a group it should not touch\n{Describe(stray)}");
        }

        private static string Describe(IReadOnlyList<ParityMismatch> mismatches)
        {
            if (mismatches.Count == 0) return "no mismatches";

            const int Shown = 24;
            var text = new StringBuilder();
            text.Append(mismatches.Count).Append(" mismatch(es) between the GameObject and DOTS adapters:");
            for (var i = 0; i < mismatches.Count && i < Shown; i++)
            {
                text.Append("\n  ").Append(mismatches[i]);
            }

            if (mismatches.Count > Shown) text.Append("\n  ... and ").Append(mismatches.Count - Shown).Append(" more");
            return text.ToString();
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    // The comparison: a state struct, and a diff that returns named mismatches.
    // ═════════════════════════════════════════════════════════════════════════════

    /// <summary>The field groups a mismatch is attributed to.</summary>
    internal enum ParityGroup
    {
        Presence,
        Position,
        Height,
        Health,
        Action,
        Events,
    }

    internal enum ParityRole
    {
        Target,
        Source,
    }

    /// <summary>One call the animation seam made on an entity's view.</summary>
    internal readonly struct ParityAction : IEquatable<ParityAction>
    {
        public readonly SimAction Action;
        public readonly bool Retriggered;

        public ParityAction(SimAction action, bool retriggered)
        {
            Action = action;
            Retriggered = retriggered;
        }

        public bool Equals(ParityAction other) => Action == other.Action && Retriggered == other.Retriggered;

        public override bool Equals(object obj) => obj is ParityAction other && Equals(other);

        public override int GetHashCode() => ((int)Action * 397) ^ (Retriggered ? 1 : 0);

        public override string ToString() => $"{Action}{(Retriggered ? "+retrigger" : string.Empty)}";
    }

    /// <summary>One game event as one entity received it.</summary>
    internal readonly struct ParityEvent : IEquatable<ParityEvent>
    {
        public readonly GameEventType Type;
        public readonly int Amount;
        public readonly ParityRole Role;
        public readonly string SourceId;
        public readonly string TargetId;
        public readonly uint AbilityId;
        public readonly GameEventFlags Flags;

        public ParityEvent(
            GameEventType type, int amount, ParityRole role,
            string sourceId, string targetId, uint abilityId, GameEventFlags flags)
        {
            Type = type;
            Amount = amount;
            Role = role;
            SourceId = sourceId ?? string.Empty;
            TargetId = targetId ?? string.Empty;
            AbilityId = abilityId;
            Flags = flags;
        }

        public bool Equals(ParityEvent other) =>
            Type == other.Type && Amount == other.Amount && Role == other.Role
            && string.Equals(SourceId, other.SourceId, StringComparison.Ordinal)
            && string.Equals(TargetId, other.TargetId, StringComparison.Ordinal)
            && AbilityId == other.AbilityId && Flags == other.Flags;

        public override bool Equals(object obj) => obj is ParityEvent other && Equals(other);

        public override int GetHashCode() => ((int)Type * 397) ^ Amount ^ ((int)Role << 8);

        public override string ToString() =>
            $"{Type}({Role}: {(SourceId.Length == 0 ? "-" : SourceId)}->{(TargetId.Length == 0 ? "-" : TargetId)}, " +
            $"amount={Amount}, ability={AbilityId}, flags={Flags})";
    }

    /// <summary>
    /// What one adapter holds for one entity id after one frame — everything the comparison reads,
    /// in one place, in the adapter-neutral shape both harnesses fill.
    /// </summary>
    /// <remarks>
    /// <c>Server*</c> is the server's frame (Z up). <c>World*</c> is Unity's, under the XZ plane
    /// mapping both adapters use: <c>(x, z, y)</c>. For the GameObject adapter both come from what
    /// it was told and what its transform holds (less the sink's pivot offset, which is a prefab
    /// presentation detail the DOTS mirror has no counterpart of); for the DOTS adapter the world
    /// position is the mirror's <c>LocalTransform</c> and the server position is that, mapped
    /// back. <see cref="Calls"/> and <see cref="Events"/> are the whole history for the id, so a
    /// despawned entity keeps what it received.
    /// </remarks>
    internal sealed class ParityEntity
    {
        public string Id;
        public bool Present;
        public float ServerX, ServerY, ServerZ;
        public float WorldX, WorldY, WorldZ;
        public int Hp, MaxHp;
        public uint FacingBrad;
        public SimAction Action;
        public uint ActionSeq;
        public List<ParityAction> Calls;
        public List<ParityEvent> Events;
    }

    internal sealed class ParityMismatch
    {
        public string Frame;
        public string Id;
        public string Field;
        public string GoValue;
        public string DotsValue;

        public ParityGroup Group => ParityDiff.GroupOf(Field);

        public override string ToString() =>
            $"[{Frame}] {Id}.{Field}: GameObject={GoValue} DOTS={DotsValue}";
    }

    internal static class ParityDiff
    {
        private const float Tolerance = 1e-4f;

        /// <summary>
        /// Every difference between the two adapters' states for one frame, each naming its field.
        /// An entity present in only one of the two is reported as a single presence mismatch and
        /// its other fields are not compared; the histories are compared whether or not it is.
        /// </summary>
        public static List<ParityMismatch> Compare(
            string frame,
            IReadOnlyDictionary<string, ParityEntity> go,
            IReadOnlyDictionary<string, ParityEntity> dots)
        {
            var mismatches = new List<ParityMismatch>();
            var ids = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var id in go.Keys) ids.Add(id);
            foreach (var id in dots.Keys) ids.Add(id);

            foreach (var id in ids)
            {
                go.TryGetValue(id, out var g);
                dots.TryGetValue(id, out var d);

                if (g == null || d == null)
                {
                    Add(mismatches, frame, id, "Present", g != null ? "known" : "unknown", d != null ? "known" : "unknown");
                    continue;
                }

                if (g.Present != d.Present)
                {
                    Add(mismatches, frame, id, "Present", g.Present.ToString(), d.Present.ToString());
                }

                if (g.Present && d.Present)
                {
                    Float(mismatches, frame, id, "ServerX", g.ServerX, d.ServerX);
                    Float(mismatches, frame, id, "ServerY", g.ServerY, d.ServerY);
                    Float(mismatches, frame, id, "ServerZ", g.ServerZ, d.ServerZ);
                    Float(mismatches, frame, id, "WorldX", g.WorldX, d.WorldX);
                    Float(mismatches, frame, id, "WorldY", g.WorldY, d.WorldY);
                    Float(mismatches, frame, id, "WorldZ", g.WorldZ, d.WorldZ);
                    Exact(mismatches, frame, id, "Hp", g.Hp, d.Hp);
                    Exact(mismatches, frame, id, "MaxHp", g.MaxHp, d.MaxHp);
                    Exact(mismatches, frame, id, "FacingBrad", g.FacingBrad, d.FacingBrad);
                    Exact(mismatches, frame, id, "Action", g.Action, d.Action);
                    Exact(mismatches, frame, id, "ActionSeq", g.ActionSeq, d.ActionSeq);
                }

                Sequence(mismatches, frame, id, "AnimationCalls", g.Calls, d.Calls);
                Sequence(mismatches, frame, id, "GameEvents", g.Events, d.Events);
            }

            return mismatches;
        }

        public static ParityGroup GroupOf(string field)
        {
            switch (field)
            {
                case "Present": return ParityGroup.Presence;
                case "ServerX":
                case "ServerY":
                case "WorldX":
                case "WorldZ": return ParityGroup.Position;
                case "ServerZ":
                case "WorldY": return ParityGroup.Height;
                case "Hp":
                case "MaxHp": return ParityGroup.Health;
                case "FacingBrad":
                case "Action":
                case "ActionSeq":
                case "AnimationCalls": return ParityGroup.Action;
                case "GameEvents": return ParityGroup.Events;
                default: throw new ArgumentOutOfRangeException(nameof(field), field, "unmapped parity field");
            }
        }

        private static void Add(List<ParityMismatch> into, string frame, string id, string field, string go, string dots)
        {
            into.Add(new ParityMismatch { Frame = frame, Id = id, Field = field, GoValue = go, DotsValue = dots });
        }

        private static void Float(List<ParityMismatch> into, string frame, string id, string field, float go, float dots)
        {
            if (Math.Abs(go - dots) <= Tolerance) return;
            Add(into, frame, id, field, go.ToString("0.####", CultureInfo.InvariantCulture), dots.ToString("0.####", CultureInfo.InvariantCulture));
        }

        private static void Exact<T>(List<ParityMismatch> into, string frame, string id, string field, T go, T dots)
        {
            if (EqualityComparer<T>.Default.Equals(go, dots)) return;
            Add(into, frame, id, field, go.ToString(), dots.ToString());
        }

        private static void Sequence<T>(
            List<ParityMismatch> into, string frame, string id, string field,
            List<T> go, List<T> dots)
        {
            var same = go.Count == dots.Count;
            for (var i = 0; same && i < go.Count; i++)
            {
                same = EqualityComparer<T>.Default.Equals(go[i], dots[i]);
            }

            if (same) return;
            Add(into, frame, id, field, Join(go), Join(dots));
        }

        private static string Join<T>(List<T> items)
        {
            if (items.Count == 0) return "[]";
            var text = new StringBuilder("[");
            for (var i = 0; i < items.Count; i++)
            {
                if (i > 0) text.Append("; ");
                text.Append(items[i]);
            }

            return text.Append(']').ToString();
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    // Fault injection: one field dropped or altered on the way into ONE adapter.
    // ═════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// A deliberate defect in the input of one adapter, standing in for "this field is wired in
    /// one adapter and not the other". View-level faults are applied by a decorator around the
    /// view the binder is given; event faults by the harness, which owns how events are fed.
    /// </summary>
    internal sealed class AdapterFault
    {
        public static readonly AdapterFault None = new AdapterFault();

        public float XOffset;
        public bool ZeroHp;
        public bool SwallowActionSeq;
        public bool SwallowEvents;

        public bool AffectsView => XOffset != 0f || ZeroHp || SwallowActionSeq;

        public static AdapterFault ShiftX(float offset) => new AdapterFault { XOffset = offset };

        public static AdapterFault ZeroHealth() => new AdapterFault { ZeroHp = true };

        public static AdapterFault DropActionSeq() => new AdapterFault { SwallowActionSeq = true };

        public static AdapterFault DropEvents() => new AdapterFault { SwallowEvents = true };

        /// <summary>
        /// The view to hand the binder. The adapter itself when there is no view fault, so the
        /// fault-free run is wired exactly as production wires it; otherwise a decorator that
        /// implements the same optional interfaces the adapter does, because the binder's choice
        /// of which calls to make depends on exactly that.
        /// </summary>
        public IEntityView Wrap(IEntityView inner)
        {
            if (!AffectsView) return inner;
            return inner is IEntityStateView state
                ? new FaultingStateView(inner, (IEntityPoseView)inner, state, this)
                : new FaultingView(inner, (IEntityPoseView)inner, this);
        }

        private class FaultingView : IEntityView, IEntityPoseView
        {
            private readonly IEntityView _view;
            private readonly IEntityPoseView _pose;
            protected readonly AdapterFault Fault;

            public FaultingView(IEntityView view, IEntityPoseView pose, AdapterFault fault)
            {
                _view = view;
                _pose = pose;
                Fault = fault;
            }

            public void Spawn(string id, bool isLocal, string type) => _view.Spawn(id, isLocal, type);

            public void Despawn(string id) => _view.Despawn(id);

            public void SetState(string id, float x, float y, int hp, int maxHp) =>
                _view.SetState(id, x + Fault.XOffset, y, Fault.ZeroHp ? 0 : hp, maxHp);

            public void SetPose(string id, uint facingBrad, SimAction action, uint actionSeq) =>
                _pose.SetPose(id, facingBrad, action, Fault.SwallowActionSeq ? 0u : actionSeq);
        }

        private sealed class FaultingStateView : FaultingView, IEntityStateView
        {
            private readonly IEntityStateView _state;

            public FaultingStateView(IEntityView view, IEntityPoseView pose, IEntityStateView state, AdapterFault fault)
                : base(view, pose, fault)
            {
                _state = state;
            }

            public void SetState(string id, float x, float y, float z, int hp, int maxHp) =>
                _state.SetState(id, x + Fault.XOffset, y, z, Fault.ZeroHp ? 0 : hp, maxHp);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    // The scripted stream.
    // ═════════════════════════════════════════════════════════════════════════════

    internal sealed class ScriptFrame
    {
        public string Label;
        public double TimeMs;

        /// <summary>False for a render-only frame: the binder is ticked again with no new snapshot.</summary>
        public bool HasSnapshot;

        public ResolvedSnapshot Snapshot;
    }

    /// <summary>
    /// One stream of Netcode snapshots that exercises every field the comparison reads: three
    /// entities including the local one, moves with a non-zero height, hp changes, a pose with a
    /// repeated Attacking action and a bumped counter, a zero counter, damage and heal events
    /// including a self hit and a participant the client cannot see, and a despawn.
    /// </summary>
    /// <remarks>
    /// Each snapshot is followed by a render-only frame half an interval later — the binder is
    /// ticked once per rendered frame by a real client, and the frames between snapshots are where
    /// an unchanged pose is re-sent and an interpolated position is written.
    /// </remarks>
    internal static class ParityScript
    {
        public const string LocalId = "local-1";

        private const double FirstSnapshotMs = 1000.0;
        private const double SnapshotIntervalMs = 100.0;
        private const long TickStep = 4;

        public static List<ScriptFrame> Build()
        {
            var frames = new List<ScriptFrame>();
            var index = 0;
            long tick = 100;

            void Snapshot(bool full, ResolvedEntity[] entities, string[] removed, ResolvedGameEvent[] events)
            {
                var time = FirstSnapshotMs + index * SnapshotIntervalMs;
                frames.Add(new ScriptFrame
                {
                    Label = "f" + index,
                    TimeMs = time,
                    HasSnapshot = true,
                    Snapshot = new ResolvedSnapshot(tick, 0L, full, entities, removed, events),
                });
                frames.Add(new ScriptFrame
                {
                    Label = "f" + index + "r",
                    TimeMs = time + SnapshotIntervalMs / 2.0,
                });

                index++;
                tick += TickStep;
            }

            // f0 — a keyframe: the local player, an ally, a mob. Every one carries a height.
            Snapshot(true,
                new[]
                {
                    Row(LocalId, "player", 1f, 2f, 0.5f, 100, 100, SimAction.Idle, 0u, 16384u),
                    Row("ally-1", "player", 10f, 0f, 0f, 80, 100, SimAction.Idle, 0u, 8192u),
                    Row("mob-1", "mob", -4f, 6f, 1.5f, 50, 60, SimAction.Idle, 0u, 32768u),
                },
                null, null);

            // f1 — a delta: the local player and the ally move, climbing; the mob is not mentioned.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 1.5f, 2.25f, 0.75f, 100, 100, SimAction.Moving, 1u, 16384u),
                    Row("ally-1", "player", 10.5f, 0.5f, 0.25f, 80, 100, SimAction.Moving, 1u, 8192u),
                },
                null, null);

            // f2 — the local player attacks the mob and the mob loses hp.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 2f, 2.5f, 1f, 100, 100, SimAction.Attacking, 2u, 16385u),
                    Row("mob-1", "mob", -4f, 6f, 1.5f, 40, 60, SimAction.Idle, 0u, 32768u),
                },
                null,
                new[] { Hit(GameEventType.Damage, LocalId, "mob-1", 10, 5u) });

            // f3 — a SECOND swing (same action, bumped counter); the ally's counter goes to zero.
            // Three events: mob hits local, the mob hits itself, something outside the area of
            // interest hits the ally.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 2f, 2.5f, 1f, 60, 100, SimAction.Attacking, 3u, 16385u),
                    Row("ally-1", "player", 11f, 1f, 0.5f, 73, 100, SimAction.Moving, 0u, 8192u),
                    Row("mob-1", "mob", -4f, 6f, 1.5f, 35, 60, SimAction.Idle, 0u, 32768u),
                },
                null,
                new[]
                {
                    Hit(GameEventType.Damage, "mob-1", LocalId, 40),
                    Hit(GameEventType.Damage, "mob-1", "mob-1", 5),
                    Hit(GameEventType.Damage, "ghost-outside-aoi", "ally-1", 7),
                });

            // f4 — the counter is resent unchanged (no new swing); the ally starts attacking with
            // no counter at all. A heal, and a hit on a target the client cannot see.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 2.5f, 3f, 2f, 72, 100, SimAction.Attacking, 3u, 16385u),
                    Row("ally-1", "player", 11f, 1f, 0.5f, 73, 100, SimAction.Attacking, 0u, 8192u),
                },
                null,
                new[]
                {
                    Hit(GameEventType.Heal, "ally-1", LocalId, 12),
                    Hit(GameEventType.Damage, LocalId, "ghost-target", 3),
                });

            // f5 — the mob despawns. The local counter drops to zero with the action unchanged.
            // A self heal.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 3f, 3.5f, 1.25f, 77, 100, SimAction.Attacking, 0u, 16385u),
                    Row("ally-1", "player", 11.5f, 1.5f, 0f, 73, 100, SimAction.Idle, 0u, 8192u),
                },
                new[] { "mob-1" },
                new[] { Hit(GameEventType.Heal, LocalId, LocalId, 5) });

            // f6 — the ally dies to a critical hit; an event with no target at all.
            Snapshot(false,
                new[]
                {
                    Row(LocalId, "player", 3.5f, 4f, 0.5f, 77, 100, SimAction.Moving, 5u, 16384u),
                    Row("ally-1", "player", 11.5f, 1.5f, 0f, 0, 100, SimAction.Dead, 0u, 8192u),
                },
                null,
                new[]
                {
                    Hit(GameEventType.Damage, LocalId, "ally-1", 73, 0u, GameEventFlags.Critical),
                    Hit(GameEventType.XpGain, LocalId, string.Empty, 50),
                });

            // The tail: render frames only, so the interpolated remotes settle and a pose that is
            // re-sent with nothing changed is seen to announce nothing.
            var lastSnapshotMs = FirstSnapshotMs + (index - 1) * SnapshotIntervalMs;
            for (var i = 1; i <= 2; i++)
            {
                frames.Add(new ScriptFrame
                {
                    Label = "tail" + i,
                    TimeMs = lastSnapshotMs + SnapshotIntervalMs * (1 + i),
                });
            }

            return frames;
        }

        private static ResolvedEntity Row(
            string id, string type, float x, float y, float z, int hp, int maxHp,
            SimAction action, uint actionSeq, uint facingBrad)
        {
            var core = new ResolvedEntity(id, type, x, y, hp, maxHp, 5f, facingBrad, action, actionSeq);
            return z == 0f
                ? core
                : new ResolvedEntity(in core, z, 0f, 0f, 0f, null, 0u, null, null, null, null);
        }

        private static ResolvedGameEvent Hit(
            GameEventType type, string source, string target, int amount,
            uint abilityId = 0u, GameEventFlags flags = GameEventFlags.None) =>
            new ResolvedGameEvent(type, source, target, amount, abilityId, flags);
    }

    // ═════════════════════════════════════════════════════════════════════════════
    // The two harnesses and the rig that drives them side by side.
    // ═════════════════════════════════════════════════════════════════════════════

    /// <summary>A clock the test moves by hand, shared by both binders so they see the same time.</summary>
    internal sealed class ManualViewClock : IViewClock
    {
        public double NowMs { get; set; }
    }

    internal sealed class ParityRun
    {
        public readonly List<ParityMismatch> Mismatches = new List<ParityMismatch>();
        public readonly List<Dictionary<string, ParityEntity>> GoFrames = new List<Dictionary<string, ParityEntity>>();
        public readonly List<Dictionary<string, ParityEntity>> DotsFrames = new List<Dictionary<string, ParityEntity>>();
    }

    /// <summary>Both adapters, one clock, one script.</summary>
    internal sealed class ParityRig : IDisposable
    {
        private readonly ManualViewClock _clock = new ManualViewClock();
        private readonly GameObjectHarness _go;
        private readonly DotsHarness _dots;

        public ParityRig(AdapterFault goFault, AdapterFault dotsFault)
        {
            _go = new GameObjectHarness(_clock, goFault);
            _dots = new DotsHarness(_clock, dotsFault);
        }

        public ParityRun Play(IReadOnlyList<ScriptFrame> script)
        {
            var run = new ParityRun();
            for (var i = 0; i < script.Count; i++)
            {
                var frame = script[i];
                _clock.NowMs = frame.TimeMs;

                if (frame.HasSnapshot)
                {
                    _go.Step(frame.Snapshot, ParityScript.LocalId);
                    _dots.Step(frame.Snapshot, ParityScript.LocalId);
                }
                else
                {
                    _go.Render(ParityScript.LocalId);
                    _dots.Render(ParityScript.LocalId);
                }

                var go = _go.Capture();
                var dots = _dots.Capture();
                run.GoFrames.Add(go);
                run.DotsFrames.Add(dots);
                run.Mismatches.AddRange(ParityDiff.Compare(frame.Label, go, dots));
            }

            return run;
        }

        public void Dispose()
        {
            _dots.Dispose();
            _go.Dispose();
        }
    }

    /// <summary>What both harnesses keep per entity id for the life of the run.</summary>
    internal sealed class ParityHistory
    {
        public readonly List<ParityAction> Calls = new List<ParityAction>();
        public readonly List<ParityEvent> Events = new List<ParityEvent>();
    }

    internal sealed class GameObjectHarness : IDisposable
    {
        private readonly AdapterFault _fault;
        private readonly NcWorldState _world = new NcWorldState();
        private readonly Dictionary<string, ParityHistory> _history = new Dictionary<string, ParityHistory>(StringComparer.Ordinal);
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<GameObject> _prefabs = new List<GameObject>();
        private readonly GameObjectViewPool _pool;
        private readonly NetworkEntityRegistry _registry = new NetworkEntityRegistry();
        private readonly GameObjectTransformSink _sink = new GameObjectTransformSink();
        private readonly NetworkEntityViews _views;
        private readonly GameEventRouter _router;
        private readonly WorldViewBinder _binder;

        public GameObjectHarness(IViewClock clock, AdapterFault fault)
        {
            _fault = fault;

            var resolver = new PrefabTable();
            resolver.Set("player", MakePrefab("parity-prefab-player"));
            resolver.Set("mob", MakePrefab("parity-prefab-mob"));

            _pool = new GameObjectViewPool(resolver, null, 8, new Subscriber(this));
            _views = new NetworkEntityViews(_pool, _registry, _sink);
            _router = new GameEventRouter(_registry, 1);
            _binder = new WorldViewBinder(fault.Wrap(_views), null, clock);
        }

        /// <summary>A snapshot arrives: merged, rendered, its events routed.</summary>
        public void Step(ResolvedSnapshot snapshot, string localId)
        {
            _world.Apply(snapshot);
            _binder.Tick(_world, localId);

            _router.Enqueue(_fault.SwallowEvents
                ? new ResolvedSnapshot(snapshot.Tick, 0L, false, null, null, null)
                : snapshot);
            _router.Flush();
        }

        /// <summary>A frame with no new snapshot.</summary>
        public void Render(string localId)
        {
            _binder.Tick(_world, localId);
            _router.Flush();
        }

        public Dictionary<string, ParityEntity> Capture()
        {
            var states = new Dictionary<string, ParityEntity>(StringComparer.Ordinal);
            foreach (var id in _seen)
            {
                var history = HistoryOf(id);
                var state = new ParityEntity
                {
                    Id = id,
                    Calls = new List<ParityAction>(history.Calls),
                    Events = new List<ParityEvent>(history.Events),
                };

                if (_registry.TryGet(id, out var entity))
                {
                    var position = entity.transform.position;
                    state.Present = true;
                    state.ServerX = entity.X;
                    state.ServerY = entity.Y;
                    state.ServerZ = entity.Z;
                    state.WorldX = position.x;
                    // The sink lifts the transform by the prefab's pivot height; the DOTS mirror
                    // has no such offset, so it is taken back off to compare the same quantity.
                    state.WorldY = position.y - _sink.PivotHeight;
                    state.WorldZ = position.z;
                    state.Hp = entity.Hp;
                    state.MaxHp = entity.MaxHp;
                    state.FacingBrad = entity.FacingBrad;
                    state.Action = entity.Action;
                    state.ActionSeq = entity.ActionSeq;
                }

                states[id] = state;
            }

            return states;
        }

        public void Dispose()
        {
            _views.Dispose();
            _pool.Dispose();
            for (var i = _prefabs.Count - 1; i >= 0; i--)
            {
                if (_prefabs[i] != null) UnityEngine.Object.DestroyImmediate(_prefabs[i]);
            }

            _prefabs.Clear();
        }

        private ParityHistory HistoryOf(string id)
        {
            if (!_history.TryGetValue(id, out var history))
            {
                history = new ParityHistory();
                _history[id] = history;
            }

            return history;
        }

        private GameObject MakePrefab(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.AddComponent<GoEntity>();
            _prefabs.Add(go);
            return go;
        }

        private sealed class PrefabTable : IViewPrefabResolver
        {
            private readonly Dictionary<string, GameObject> _byType = new Dictionary<string, GameObject>();

            public void Set(string entityType, GameObject prefab) => _byType[entityType] = prefab;

            public bool TryResolve(string entityType, string contentId, out GameObject prefab)
            {
                prefab = null;
                return !string.IsNullOrEmpty(entityType) && _byType.TryGetValue(entityType, out prefab);
            }
        }

        /// <summary>
        /// Attaches the recording subscriptions to a view's entity the first time the pool hands
        /// it out. The id is read at the moment of each notification, because a pooled view serves
        /// different entities over its life.
        /// </summary>
        private sealed class Subscriber : IGameObjectViewPoolLifecycle
        {
            private readonly GameObjectHarness _owner;
            private readonly HashSet<GoEntity> _subscribed = new HashSet<GoEntity>();

            public Subscriber(GameObjectHarness owner)
            {
                _owner = owner;
            }

            public void OnAcquired(ViewPrefabKey key, GameObject instance)
            {
                if (!instance.TryGetComponent(out GoEntity entity) || !_subscribed.Add(entity)) return;

                entity.Spawned += e => _owner._seen.Add(e.Id);

                entity.GameEventReceived += (e, gameEvent, role) =>
                    _owner.HistoryOf(e.Id).Events.Add(new ParityEvent(
                        gameEvent.Type,
                        gameEvent.Amount,
                        role == GameEventRole.Target ? ParityRole.Target : ParityRole.Source,
                        gameEvent.SourceId,
                        gameEvent.TargetId,
                        gameEvent.AbilityId,
                        gameEvent.Flags));

                // Animation: the engine-free tracker, driven exactly as NetworkAnimatorBridge drives
                // it at Netcode v0.58.0 (Reset on Spawned and Despawned, Observe on PoseChanged, one
                // report per true Observe), one tracker per pooled view as the bridge keeps one per
                // component. The bridge itself is not on the prefab: it binds to its entity in
                // OnEnable, which Unity does not run in Edit Mode for a component without
                // [ExecuteAlways], and its Bind() is internal to Cuvara.Netcode.GameObjects, so in
                // an EditMode test it would never subscribe and never report. The tracker holds the
                // whole once-per-occurrence rule, so this records the same (action, retriggered)
                // stream the bridge would hand its Animator.
                var tracker = new ActionRetriggerTracker();
                entity.Spawned += e => tracker.Reset();
                entity.Despawned += e => tracker.Reset();
                entity.PoseChanged += e =>
                {
                    if (tracker.Observe(e.Action, e.ActionSeq, out var retriggered))
                    {
                        _owner.HistoryOf(e.Id).Calls.Add(new ParityAction(e.Action, retriggered));
                    }
                };
            }

            public void OnReleased(ViewPrefabKey key, GameObject instance)
            {
            }
        }
    }

    internal sealed class DotsHarness : IDisposable
    {
        private const string Archetype = "parity-archetype";

        private readonly AdapterFault _fault;
        private readonly NcWorldState _world = new NcWorldState();
        private readonly Dictionary<string, ParityHistory> _history = new Dictionary<string, ParityHistory>(StringComparer.Ordinal);
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);

        private readonly World _ecs;
        private readonly EntityManager _entityManager;
        private readonly ReceiverViewAssetProvider _provider = new ReceiverViewAssetProvider();
        private readonly EntityViewRegistry _registry;
        private readonly ViewConfig _config;
        private readonly ViewArchetypeLibrary _library;
        private readonly ViewConfigCatalog _catalog;
        private readonly DotsEntityView _view;
        private readonly Entity _viewEntity;
        private readonly WorldViewBinder _binder;

        public DotsHarness(IViewClock clock, AdapterFault fault)
        {
            _fault = fault;
            _ecs = new World("Cuvara.DOTS.AdapterParityTests");
            _entityManager = _ecs.EntityManager;

            _registry = new EntityViewRegistry(_provider);
            DotsViewBootstrap.Install(_ecs, _registry);

            _config = ScriptableObject.CreateInstance<ViewConfig>();
            _config.Configure("player");
            _library = ScriptableObject.CreateInstance<ViewArchetypeLibrary>();
            _library.Configure(new ViewArchetypeLibrary.Entry { Name = Archetype, Config = _config });

            _catalog = new ViewConfigCatalog();
            _catalog.Build(_library);
            _catalog.Install(_ecs);

            _view = new DotsEntityView(
                _catalog,
                new TypeArchetypeResolver(
                    Archetype, null,
                    new TypeArchetypeResolver.Rule("player", Archetype),
                    new TypeArchetypeResolver.Rule("mob", Archetype)),
                SnapshotSpaceMapping.XZPlane);
            _viewEntity = DotsNetcodeBootstrap.Install(_ecs, _view);

            _binder = new WorldViewBinder(fault.Wrap(_view), null, clock);
        }

        public void Step(ResolvedSnapshot snapshot, string localId)
        {
            _world.Apply(snapshot);
            _binder.Tick(_world, localId);

            if (!_fault.SwallowEvents) _view.EnqueueGameEvents(snapshot.Events);

            Tick();
            HarvestEvents();
            Settle();
        }

        public void Render(string localId)
        {
            _binder.Tick(_world, localId);

            Tick();
            HarvestEvents();
            Settle();
        }

        public Dictionary<string, ParityEntity> Capture()
        {
            var live = new Dictionary<string, Entity>(StringComparer.Ordinal);
            using (var query = _entityManager.CreateEntityQuery(ComponentType.ReadOnly<DotsEntityTag>()))
            using (var entities = query.ToEntityArray(Allocator.Temp))
            {
                for (var i = 0; i < entities.Length; i++)
                {
                    var id = _entityManager.GetComponentData<DotsEntityTag>(entities[i]).Id.ToString();
                    live[id] = entities[i];
                    _seen.Add(id);
                }
            }

            var states = new Dictionary<string, ParityEntity>(StringComparer.Ordinal);
            foreach (var id in _seen)
            {
                var history = HistoryOf(id);
                var state = new ParityEntity
                {
                    Id = id,
                    Calls = new List<ParityAction>(history.Calls),
                    Events = new List<ParityEvent>(history.Events),
                };

                if (live.TryGetValue(id, out var entity))
                {
                    var position = _entityManager.GetComponentData<LocalTransform>(entity).Position;
                    var health = _entityManager.GetComponentData<NetworkEntityState>(entity);

                    state.Present = true;
                    // World space is the mirror's transform. The server frame is that mapped back
                    // through the XZ plane the adapter was built with: server (x, y, z) is
                    // world (x, z, y), so server x = world x, y = world z, z = world y.
                    state.WorldX = position.x;
                    state.WorldY = position.y;
                    state.WorldZ = position.z;
                    state.ServerX = position.x;
                    state.ServerY = position.z;
                    state.ServerZ = position.y;
                    state.Hp = health.Hp;
                    state.MaxHp = health.MaxHp;

                    if (_entityManager.HasComponent<EntityPose>(entity))
                    {
                        var pose = _entityManager.GetComponentData<EntityPose>(entity);
                        state.FacingBrad = pose.FacingBrad;
                        state.Action = pose.Action;
                        state.ActionSeq = pose.ActionSeq;
                    }
                }

                states[id] = state;
            }

            return states;
        }

        public void Dispose()
        {
            DotsNetcodeBootstrap.Uninstall(_ecs);
            _catalog.Dispose();
            UnityEngine.Object.DestroyImmediate(_library);
            UnityEngine.Object.DestroyImmediate(_config);
            DotsViewBootstrap.Uninstall(_ecs);
            _ecs.Dispose();
            _provider.DestroyHanded();
        }

        private void Tick()
        {
            _ecs.GetExistingSystemManaged<NetcodeSystemGroup>().Update();
            _ecs.GetExistingSystemManaged<ViewSystemGroup>().Update();
        }

        /// <summary>
        /// One more pass with nothing queued. A view is provisioned inside the presentation group
        /// and a pose is announced to it from the same group, so the frame in which an entity
        /// first appears may need the second pass to deliver its first action; either way the
        /// comparison is per frame, not per pass. The event buffer is cleared by every drain, so
        /// it is read before this pass, never after.
        /// </summary>
        private void Settle()
        {
            Tick();
            HarvestCalls();
        }

        /// <summary>
        /// Turns the drained <see cref="NetworkGameEvent"/> buffer into per-entity deliveries by
        /// the rule the GameObject router documents: the target gets it, the source gets it too
        /// unless it is the target itself, and a participant with no mirror receives nothing.
        /// </summary>
        private void HarvestEvents()
        {
            var buffer = _entityManager.GetBuffer<NetworkGameEvent>(_viewEntity);
            for (var i = 0; i < buffer.Length; i++)
            {
                var e = buffer[i];
                var sourceId = e.SourceId.ToString();
                var targetId = e.TargetId.ToString();

                if (e.HasTarget)
                {
                    HistoryOf(targetId).Events.Add(
                        new ParityEvent(e.Type, e.Amount, ParityRole.Target, sourceId, targetId, e.AbilityId, e.Flags));
                }

                var hitItself = e.HasTarget && string.Equals(sourceId, targetId, StringComparison.Ordinal);
                if (e.HasSource && !hitItself)
                {
                    HistoryOf(sourceId).Events.Add(
                        new ParityEvent(e.Type, e.Amount, ParityRole.Source, sourceId, targetId, e.AbilityId, e.Flags));
                }
            }
        }

        /// <summary>Moves what each view's receiver has recorded since the last frame into the history.</summary>
        private void HarvestCalls()
        {
            using var query = _entityManager.CreateEntityQuery(
                ComponentType.ReadOnly<DotsEntityTag>(), ComponentType.ReadOnly<EntityViewLink>());
            using var entities = query.ToEntityArray(Allocator.Temp);

            for (var i = 0; i < entities.Length; i++)
            {
                var id = _entityManager.GetComponentData<DotsEntityTag>(entities[i]).Id.ToString();
                var go = _registry.Get(_entityManager.GetComponentData<EntityViewLink>(entities[i]).ViewId);
                if (go == null || !go.TryGetComponent(out ReceiverViewAssetProvider.Receiver receiver)) continue;

                var calls = HistoryOf(id).Calls;
                for (; receiver.Consumed < receiver.Calls.Count; receiver.Consumed++)
                {
                    calls.Add(receiver.Calls[receiver.Consumed]);
                }
            }
        }

        private ParityHistory HistoryOf(string id)
        {
            if (!_history.TryGetValue(id, out var history))
            {
                history = new ParityHistory();
                _history[id] = history;
            }

            return history;
        }

        /// <summary>
        /// Every acquired view already carries an <see cref="IEntityAnimationReceiver"/> that
        /// records what the seam told it — the way a real prefab would — so no action is ever
        /// reported to a view that was not yet listening.
        /// </summary>
        private sealed class ReceiverViewAssetProvider : IViewAssetProvider
        {
            private readonly List<GameObject> _handed = new List<GameObject>();

            public sealed class Receiver : MonoBehaviour, IEntityAnimationReceiver
            {
                public readonly List<ParityAction> Calls = new List<ParityAction>();

                /// <summary>How many of <see cref="Calls"/> the harness has already moved on.</summary>
                public int Consumed;

                public void OnAction(SimAction action, bool retriggered) => Calls.Add(new ParityAction(action, retriggered));
            }

            public System.Threading.Tasks.Task PrewarmAsync(
                string key, int count, System.Threading.CancellationToken cancellationToken = default) =>
                System.Threading.Tasks.Task.CompletedTask;

            public bool IsWarm(string key) => true;

            public GameObject Acquire(string key, Vector3 position, Quaternion rotation, Transform parent = null)
            {
                var instance = new GameObject(key);
                instance.transform.SetPositionAndRotation(position, rotation);
                if (parent != null) instance.transform.SetParent(parent, true);
                instance.AddComponent<Receiver>();
                _handed.Add(instance);
                return instance;
            }

            public System.Threading.Tasks.Task<GameObject> AcquireAsync(
                string key, Vector3 position, Quaternion rotation, Transform parent = null,
                System.Threading.CancellationToken cancellationToken = default) =>
                System.Threading.Tasks.Task.FromResult(Acquire(key, position, rotation, parent));

            public void ReleaseInstance(GameObject instance)
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
            }

            public void Release(string key)
            {
            }

            /// <summary>Whatever the registry did not release before the world went away.</summary>
            public void DestroyHanded()
            {
                for (var i = _handed.Count - 1; i >= 0; i--)
                {
                    if (_handed[i] != null) UnityEngine.Object.DestroyImmediate(_handed[i]);
                }

                _handed.Clear();
            }
        }
    }
}
