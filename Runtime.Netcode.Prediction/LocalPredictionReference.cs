using Cuvara.Netcode.Prediction;
using Cuvara.Netcode.World;
using Unity.Entities;

namespace Cuvara.DOTS.Netcode.Prediction
{
    /// <summary>
    /// Singleton carrying the session's predictor and the world state it reconciles against.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>One predictor instance, owned by the composition root, never constructed here.</b>
    /// <c>RecordInput</c> is called by whatever samples input; <c>Reconcile</c> is called by the
    /// driving system. If those are two different <see cref="LocalMovePredictor"/> objects, the one
    /// that reconciles has an empty input buffer forever — and an empty buffer replays nothing, so
    /// the symptom is prediction that appears to be switched on and to do nothing. That is a
    /// wiring mistake with no error message, which is why the instance arrives from outside rather
    /// than being created by the system that uses it.
    /// </para>
    /// <para>
    /// <see cref="World"/> is here because the reconciliation tick is not on the entity and cannot
    /// be: <c>IEntityView.SetState</c> carries no tick, so <c>ReconciliationAnchor</c> deliberately
    /// carries none either. <c>WorldState.AckTick</c> is the anchor's tick — netcode documents it as
    /// "the newest input tick the server accepted for this player" — and it is read from the same
    /// object the binder is merging into, so the position and the tick always come from one
    /// snapshot rather than from two that happen to be adjacent.
    /// </para>
    /// <para>
    /// <see cref="Steering"/> keeps the predictor's base-tick clock on the server's. It is netcode's
    /// <c>PredictionClockSteering</c> -- the code <c>WorldViewBinder</c> steers with -- created by
    /// <c>DotsPredictionBootstrap.Install</c> for this predictor. Its acknowledgement floor is only
    /// measured if whatever sends input also reports each send
    /// (<c>DotsPredictionBootstrap.NoteInputSent</c>); without that the lead falls back to the
    /// round trip in <c>Steering.RoundTripMs</c>, and to one snapshot interval when that is unset.
    /// </para>
    /// <para>
    /// Was a class <see cref="IComponentData"/> until Entities 6.6 deprecated managed components.
    /// The three objects now live in a <see cref="LocalPredictionState"/> behind a runtime
    /// <see cref="ManagedReferenceHolder"/> referenced through <see cref="UnityObjectRef{T}"/>;
    /// the properties read it (not Burst-compatible) and are null once <see cref="Holder"/> has
    /// been released. <c>DotsPredictionBootstrap.Install</c> is the only writer.
    /// </para>
    /// </remarks>
    public struct LocalPredictionReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="LocalPredictionState"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The session's predictor. See the type remarks.</summary>
        public LocalMovePredictor Predictor => State?.Predictor;

        /// <summary>The netcode world state the predictor reconciles against. See the type remarks.</summary>
        public WorldState World => State?.World;

        /// <summary>The clock steering for <see cref="Predictor"/>. See the type remarks.</summary>
        public PredictionClockSteering Steering => State?.Steering;

        internal LocalPredictionState State => DotsManagedReferences.Get<LocalPredictionState>(Holder);
    }
}
