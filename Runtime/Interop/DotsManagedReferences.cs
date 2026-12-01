using System;
using Unity.Entities;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cuvara.DOTS
{
    /// <summary>
    /// Creates, reads and releases the <see cref="UnityObjectRef{T}"/> handles that let unmanaged
    /// components refer to the package's managed state.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Entities 6.6 deprecates managed components and their access APIs
    /// (<c>AddComponentObject</c>, <c>GetComponentObject</c>, <c>SystemAPI.ManagedAPI</c>). The
    /// package keeps each managed object as the <see cref="ManagedReferenceHolder.Target"/> of a
    /// runtime <see cref="ManagedReferenceHolder"/> and stores a
    /// <see cref="UnityObjectRef{T}"/> to it in an unmanaged component, which is the replacement
    /// Entities 6.6 documents for data with no unmanaged form.
    /// </para>
    /// <para>
    /// Reading goes through <see cref="UnityObjectRef{T}.Value"/>, which is not Burst-compatible;
    /// every caller is a managed system or main-thread code.
    /// </para>
    /// <para>
    /// Lifetime: whoever removes the component or destroys its entity calls <see cref="Release"/>
    /// first. Holders still alive when the world is disposed are destroyed by the world's
    /// <see cref="ManagedReferenceTrackingSystem"/>, so a world disposed without uninstalling leaks
    /// nothing.
    /// </para>
    /// </remarks>
    public static class DotsManagedReferences
    {
        /// <summary>
        /// Wraps <paramref name="target"/> in a new holder owned by <paramref name="world"/> and
        /// returns the reference to store in a component.
        /// </summary>
        public static UnityObjectRef<ManagedReferenceHolder> Create(World world, object target)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!world.IsCreated) throw new ArgumentException("world is disposed", nameof(world));

            var holder = ScriptableObject.CreateInstance<ManagedReferenceHolder>();
            holder.hideFlags = HideFlags.HideAndDontSave;
            holder.Target = target;

            world.GetOrCreateSystemManaged<ManagedReferenceTrackingSystem>().Track(holder);

            return holder;
        }

        /// <summary>
        /// Clears and destroys the holder behind <paramref name="reference"/>. A default, released or
        /// already destroyed reference is a no-op, so calling this twice is safe.
        /// </summary>
        public static void Release(UnityObjectRef<ManagedReferenceHolder> reference)
        {
            var holder = reference.Value;
            if (holder == null) return;

            holder.Target = null;
            var owner = holder.Owner;
            holder.Owner = null;
            owner?.Untrack(holder);
            DestroyHolder(holder);
        }

        /// <summary>
        /// The managed object behind <paramref name="reference"/>, or null when the holder is gone or
        /// holds something that is not a <typeparamref name="T"/>.
        /// </summary>
        public static T Get<T>(UnityObjectRef<ManagedReferenceHolder> reference) where T : class
        {
            var holder = reference.Value;
            return holder != null ? holder.Target as T : null;
        }

        internal static void DestroyHolder(ManagedReferenceHolder holder)
        {
            if (holder == null) return;

            if (Application.isPlaying) Object.Destroy(holder);
            else Object.DestroyImmediate(holder);
        }
    }
}
