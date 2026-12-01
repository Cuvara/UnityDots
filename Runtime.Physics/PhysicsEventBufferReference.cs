using Unity.Entities;

namespace Cuvara.DOTS.Physics
{
    /// <summary>
    /// The unmanaged singleton published by <see cref="PhysicsEventsBootstrap"/>: a reference to the
    /// <see cref="PhysicsEventBuffer"/> rebuilt every physics step.
    /// </summary>
    /// <remarks>
    /// Replaces the managed component <see cref="PhysicsEventBuffer"/> used to be (Entities 6.6
    /// deprecates class <see cref="IComponentData"/>). Query and require this type; read the buffer
    /// through <see cref="Value"/>. Release <see cref="Holder"/> with
    /// <see cref="DotsManagedReferences.Release"/> before destroying the entity.
    /// </remarks>
    public struct PhysicsEventBufferReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="PhysicsEventBuffer"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The buffer; null once <see cref="Holder"/> has been released.</summary>
        public PhysicsEventBuffer Value => DotsManagedReferences.Get<PhysicsEventBuffer>(Holder);
    }
}
