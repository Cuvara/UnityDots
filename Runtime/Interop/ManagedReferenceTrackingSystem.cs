using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

namespace Cuvara.DOTS
{
    /// <summary>
    /// Owns every <see cref="ManagedReferenceHolder"/> created for one world, so disposing the world
    /// destroys them even when nothing was uninstalled first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The managed components this replaces died with their world. A holder is a Unity object and
    /// would outlive it, so this system keeps the world's live holders and destroys the remainder in
    /// <see cref="OnDestroy"/>, which <c>World.Dispose</c> runs.
    /// </para>
    /// <para>
    /// Created on demand by <see cref="DotsManagedReferences.Create"/> and never added to a system
    /// group: it has no per-frame work, and staying out of the groups keeps the package's update
    /// order exactly as it was.
    /// </para>
    /// </remarks>
    [DisableAutoCreation]
    internal sealed partial class ManagedReferenceTrackingSystem : SystemBase
    {
        private readonly HashSet<ManagedReferenceHolder> _holders = new HashSet<ManagedReferenceHolder>();

        internal int Count => _holders.Count;

        internal void Track(ManagedReferenceHolder holder)
        {
            holder.Owner = this;
            _holders.Add(holder);
        }

        internal void Untrack(ManagedReferenceHolder holder)
        {
            _holders.Remove(holder);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnDestroy()
        {
            if (_holders.Count == 0) return;

            var holders = new ManagedReferenceHolder[_holders.Count];
            _holders.CopyTo(holders);
            _holders.Clear();

            foreach (var holder in holders)
            {
                if (ReferenceEquals(holder, null)) continue;

                holder.Target = null;
                holder.Owner = null;
                DotsManagedReferences.DestroyHolder(holder);
            }
        }
    }
}
