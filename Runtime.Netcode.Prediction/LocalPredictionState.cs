using Cuvara.Netcode.Prediction;
using Cuvara.Netcode.World;

namespace Cuvara.DOTS.Netcode.Prediction
{
    /// <summary>
    /// The managed state behind <see cref="LocalPredictionReference"/>: the predictor, the world
    /// state it reconciles against and its clock steering.
    /// </summary>
    /// <remarks>
    /// The fields the managed <c>LocalPredictionReference</c> carried before Entities 6.6, moved
    /// into a plain object so the component itself can be unmanaged. One instance per installed
    /// singleton; <c>DotsPredictionBootstrap.Install</c> mutates it in place on a reinstall, so the
    /// steering's measurements survive when the predictor does not change.
    /// </remarks>
    internal sealed class LocalPredictionState
    {
        public LocalMovePredictor Predictor;

        public WorldState World;

        public PredictionClockSteering Steering;
    }
}
