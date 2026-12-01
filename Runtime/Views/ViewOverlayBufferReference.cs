using Unity.Entities;

namespace Cuvara.DOTS.Views
{
    /// <summary>
    /// The unmanaged singleton component that publishes the world's <see cref="ViewOverlayBuffer"/>.
    /// </summary>
    /// <remarks>
    /// Replaces the managed component <see cref="ViewOverlayBuffer"/> used to be (Entities 6.6
    /// deprecates class <see cref="IComponentData"/>). Query and require this type; read the buffer
    /// through <see cref="Value"/> (not Burst-compatible), or from outside a system through
    /// <see cref="DotsViewBootstrap.GetOverlayBuffer"/>. Created by <see cref="ViewOverlaySystem"/> on
    /// its first update and kept until the world is disposed, when the world's
    /// <see cref="ManagedReferenceTrackingSystem"/> destroys the holder.
    /// </remarks>
    public struct ViewOverlayBufferReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="ViewOverlayBuffer"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The buffer; null once <see cref="Holder"/> has been released.</summary>
        public ViewOverlayBuffer Value => DotsManagedReferences.Get<ViewOverlayBuffer>(Holder);
    }
}
