using Unity.Entities;

namespace Cuvara.DOTS.Views
{
    /// <summary>
    /// The unmanaged singleton component that publishes the world's <see cref="MinimapBuffer"/>.
    /// </summary>
    /// <remarks>
    /// Replaces the managed component <see cref="MinimapBuffer"/> used to be (Entities 6.6 deprecates class
    /// <see cref="IComponentData"/>). Query and require this type; read the buffer through
    /// <see cref="Value"/> (not Burst-compatible).
    /// <see cref="MinimapBootstrap.Uninstall"/> releases <see cref="Holder"/> with
    /// <see cref="DotsManagedReferences.Release"/> before destroying the entity.
    /// </remarks>
    public struct MinimapBufferReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="MinimapBuffer"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The buffer; null once <see cref="Holder"/> has been released.</summary>
        public MinimapBuffer Value => DotsManagedReferences.Get<MinimapBuffer>(Holder);
    }
}
