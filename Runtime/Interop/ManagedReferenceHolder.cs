using UnityEngine;

namespace Cuvara.DOTS
{
    /// <summary>
    /// Runtime-only carrier that lets an unmanaged component point at plain C# state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Entities 6.6 deprecates managed (<c>class</c>) <see cref="Unity.Entities.IComponentData"/>.
    /// The replacement it documents for data that has no unmanaged form is a
    /// <see cref="ScriptableObject"/> referenced from an unmanaged component through
    /// <see cref="Unity.Entities.UnityObjectRef{T}"/>. This is that object: it carries one arbitrary
    /// managed <see cref="Target"/> (a registry, a delegate, a buffer of native lists...).
    /// </para>
    /// <para>
    /// Never authored or saved: <see cref="DotsManagedReferences.Create"/> makes one per reference
    /// with <see cref="HideFlags.HideAndDontSave"/>, and <see cref="DotsManagedReferences.Release"/>
    /// or the world's disposal destroys it.
    /// </para>
    /// </remarks>
    public sealed class ManagedReferenceHolder : ScriptableObject
    {
        /// <summary>The managed object the owning component refers to; null once released.</summary>
        public object Target;

        /// <summary>The world-scoped tracker that destroys this holder if the world goes first.</summary>
        internal ManagedReferenceTrackingSystem Owner;
    }
}
