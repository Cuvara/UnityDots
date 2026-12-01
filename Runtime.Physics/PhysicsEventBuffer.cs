using System.Collections.Generic;
using Unity.Entities;

namespace Cuvara.DOTS.Physics
{
    /// <summary>
    /// This physics step's collision and trigger events. Rebuilt by
    /// <see cref="PhysicsEventCollectorSystem"/> every step; read by gameplay after
    /// <c>PhysicsSystemGroup</c> and before the next step.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Managed lists rather than native containers because the events already crossed the managed
    /// boundary in the collector (the tracker is managed) and the consumers of "who hit whom" are
    /// gameplay code on the main thread. A Bursted consumer should read Unity.Physics' own event
    /// streams directly; this buffer is the phase-resolved, pair-normalised view.
    /// </para>
    /// <para>
    /// Not a component itself: Entities 6.6 deprecates class <see cref="IComponentData"/>. The
    /// singleton entity carries an unmanaged <see cref="PhysicsEventBufferReference"/> whose
    /// <see cref="PhysicsEventBufferReference.Value"/> is this buffer; consumers get it from
    /// <see cref="PhysicsEventsBootstrap.Buffer"/>.
    /// </para>
    /// </remarks>
    public sealed class PhysicsEventBuffer
    {
        public readonly List<EntityCollision> Collisions = new List<EntityCollision>();
        public readonly List<EntityTriggerEvent> Triggers = new List<EntityTriggerEvent>();

        /// <summary>Physics steps the collector has processed since install.</summary>
        public int Step;
    }
}
