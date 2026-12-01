using Unity.Entities;

namespace Cuvara.DOTS.Modules
{
    /// <summary>
    /// The unmanaged component on a module's registration entity: a reference to its
    /// <see cref="DotsModuleRecord"/>.
    /// </summary>
    /// <remarks>
    /// Replaces the managed component <see cref="DotsModuleRecord"/> used to be (Entities 6.6
    /// deprecates class <see cref="IComponentData"/>). Query and require this type; read the record
    /// through <see cref="Value"/>. Release <see cref="Holder"/> with
    /// <see cref="DotsManagedReferences.Release"/> before destroying the entity.
    /// </remarks>
    public struct DotsModuleRecordReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="DotsModuleRecord"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The record; null once <see cref="Holder"/> has been released.</summary>
        public DotsModuleRecord Value => DotsManagedReferences.Get<DotsModuleRecord>(Holder);
    }
}
