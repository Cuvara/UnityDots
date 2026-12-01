using Unity.Entities;

namespace Cuvara.DOTS.Views
{
    /// <summary>
    /// Unmanaged singleton component carrying a reference to the world's
    /// <see cref="EntityViewRegistry"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// How an <c>ISystem</c> struct reaches a managed object without a static. Systems fetch it with
    /// <c>SystemAPI.GetSingleton&lt;EntityViewRegistryReference&gt;().Registry</c>. Installed by
    /// <see cref="DotsViewBootstrap"/>, which is what the VContainer extension calls — the DI
    /// container owns the registry's lifetime, the world only borrows it.
    /// </para>
    /// <para>
    /// Was a class <see cref="IComponentData"/> until Entities 6.6 deprecated managed components.
    /// The registry now sits behind a runtime <see cref="ManagedReferenceHolder"/> referenced through
    /// <see cref="UnityObjectRef{T}"/>; <see cref="Registry"/> reads it (not Burst-compatible).
    /// </para>
    /// </remarks>
    public struct EntityViewRegistryReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="EntityViewRegistry"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The registry; null once <see cref="Holder"/> has been released.</summary>
        public EntityViewRegistry Registry => DotsManagedReferences.Get<EntityViewRegistry>(Holder);
    }
}
