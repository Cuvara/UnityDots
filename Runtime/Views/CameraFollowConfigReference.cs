using Unity.Entities;

namespace Cuvara.DOTS.Views
{
    /// <summary>
    /// The unmanaged singleton component that publishes the world's <see cref="CameraFollowConfig"/>.
    /// </summary>
    /// <remarks>
    /// Replaces the managed component <see cref="CameraFollowConfig"/> used to be (Entities 6.6 deprecates class
    /// <see cref="IComponentData"/>). Query and require this type; read the config through
    /// <see cref="Value"/> (not Burst-compatible).
    /// <see cref="CameraFollowBootstrap.Uninstall"/> releases <see cref="Holder"/> with
    /// <see cref="DotsManagedReferences.Release"/> before destroying the entity.
    /// </remarks>
    public struct CameraFollowConfigReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="CameraFollowConfig"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The config; null once <see cref="Holder"/> has been released.</summary>
        public CameraFollowConfig Value => DotsManagedReferences.Get<CameraFollowConfig>(Holder);
    }
}
