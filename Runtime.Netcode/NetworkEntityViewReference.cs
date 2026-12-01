using Unity.Entities;

namespace Cuvara.DOTS.Netcode
{
    /// <summary>
    /// Singleton pointing at the session's <see cref="DotsEntityView"/>, so the drain system can
    /// reach its queue.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The thing it points at is a managed object with a managed queue, and there is no unmanaged
    /// shape for that. It was a class <see cref="IComponentData"/> until Entities 6.6 deprecated
    /// managed components; the view now sits behind a runtime <see cref="ManagedReferenceHolder"/>
    /// referenced through <see cref="UnityObjectRef{T}"/>, the same way
    /// <c>EntityViewRegistryReference</c> reaches its registry.
    /// </para>
    /// <para>
    /// Systems fetch it with <c>SystemAPI.GetSingleton&lt;NetworkEntityViewReference&gt;().View</c>.
    /// <see cref="View"/> reads through <see cref="UnityObjectRef{T}.Value"/>, which is not
    /// Burst-compatible, and that is what stops the drain system from being Bursted — a property of
    /// the queue, not a choice made here.
    /// </para>
    /// </remarks>
    public struct NetworkEntityViewReference : IComponentData
    {
        /// <summary>The runtime holder whose target is the <see cref="DotsEntityView"/>.</summary>
        public UnityObjectRef<ManagedReferenceHolder> Holder;

        /// <summary>The view; null once <see cref="Holder"/> has been released.</summary>
        public DotsEntityView View => DotsManagedReferences.Get<DotsEntityView>(Holder);
    }
}
