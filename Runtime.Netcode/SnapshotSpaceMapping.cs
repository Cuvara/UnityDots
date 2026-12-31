using Unity.Mathematics;

namespace Cuvara.DOTS.Netcode
{
    /// <summary>
    /// Places the server's <c>(x, y)</c> coordinates, and its height <c>z</c>, into the client's 3D
    /// world.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Caller-supplied, not hardcoded and not per-archetype.</b> The reference implementation this
    /// was lifted from wrote <c>new float3(x, 0.5f, y)</c> inline, and that one literal is two
    /// unrelated things fused together:
    /// </para>
    /// <list type="bullet">
    /// <item><description>
    /// <b>Which plane the server's coordinates live on</b> — a property of the <i>world</i>. Every
    /// entity in a session agrees on it, and a per-archetype setting would let two archetypes
    /// disagree about which axis is up, which is never a thing anyone wants. That is this type.
    /// </description></item>
    /// <item><description>
    /// <b>The half-height lift so a capsule's pivot sits on the ground</b> — a property of the
    /// <i>art</i>, which differs per archetype and already has a home:
    /// <see cref="Cuvara.DOTS.Configuration.ViewConfig.PositionOffset"/>, applied to the view
    /// instance by the spawn path. Keeping it there is strictly better than the sample's constant:
    /// the entity stays on the plane where gameplay maths wants it, and only the visual is lifted.
    /// </description></item>
    /// </list>
    /// <para>
    /// So the default here is <see cref="XZPlane"/> — the sample's mapping <i>minus</i> the lift —
    /// and a project whose art needs the lift authors it as a config offset rather than getting it
    /// silently applied to entity positions.
    /// </para>
    /// <para>
    /// It is a constructor argument rather than a <see cref="ViewConfig"/> field or a constant
    /// because a 2D game rendering on XY, or a server that ever changes its axis convention, is a
    /// one-line change at the composition root instead of a fork of this assembly.
    /// </para>
    /// <para>
    /// <b>Height.</b> The server's frame is Z-up: <c>x</c> and <c>y</c> are horizontal and <c>z</c>
    /// is the height of the entity's feet, 0 for a planar entity. <see cref="Up"/> is the world
    /// direction that height maps to. <see cref="XZPlane"/> uses Unity's <c>+Y</c>, the axis
    /// netcode's <c>GameObjectTransformSink</c> and <c>GameObjectEntityView</c> put the server's Z on
    /// (they write <c>(x, z + PivotHeight, y)</c>). The pivot lift is not part of this mapping, for
    /// the reason above: it is art and belongs to <c>ViewConfig.PositionOffset</c>. So the two
    /// adapters agree on the entity's position up to that per-archetype offset.
    /// <see cref="XYPlane"/> uses <c>-Z</c>; see its summary for why.
    /// </para>
    /// </remarks>
    public readonly struct SnapshotSpaceMapping
    {
        /// <summary>World direction the server's <c>+x</c> maps to.</summary>
        public readonly float3 Right;

        /// <summary>World direction the server's <c>+y</c> maps to.</summary>
        public readonly float3 Forward;

        /// <summary>
        /// World direction the server's <c>+z</c> (height) maps to. <see cref="float3.zero"/> drops
        /// the height, which places every entity on the plane as before height existed.
        /// </summary>
        public readonly float3 Up;

        /// <summary>World position of the server's origin.</summary>
        public readonly float3 Origin;

        /// <summary>
        /// A mapping with its height axis derived from the plane: <see cref="Up"/> is
        /// <c>cross(forward, right)</c>, the axis that completes the basis the way
        /// <see cref="XZPlane"/> and <see cref="XYPlane"/> complete theirs. For a unit, orthogonal
        /// <paramref name="right"/> and <paramref name="forward"/> it is a unit vector. For any
        /// other basis, or to drop the height, use the overload that takes <c>up</c>.
        /// </summary>
        public SnapshotSpaceMapping(float3 right, float3 forward, float3 origin)
            : this(right, forward, math.cross(forward, right), origin)
        {
        }

        /// <summary>A mapping with an explicit height axis.</summary>
        /// <param name="right">World direction of the server's <c>+x</c>.</param>
        /// <param name="forward">World direction of the server's <c>+y</c>.</param>
        /// <param name="up">
        /// World direction of the server's <c>+z</c> (height). <see cref="float3.zero"/> drops the
        /// height.
        /// </param>
        /// <param name="origin">World position of the server's origin.</param>
        public SnapshotSpaceMapping(float3 right, float3 forward, float3 up, float3 origin)
        {
            Right = right;
            Forward = forward;
            Up = up;
            Origin = origin;
        }

        /// <summary>
        /// Server <c>(x, y, z)</c> onto Unity's ground plane: <c>(x, z, y)</c>. The default, and what
        /// a top-down camera over an XZ world expects. Height rises on Unity's <c>+Y</c>, as in
        /// netcode's GameObject adapter; no pivot lift (see the type's remarks).
        /// </summary>
        public static SnapshotSpaceMapping XZPlane =>
            new SnapshotSpaceMapping(
                new float3(1f, 0f, 0f), new float3(0f, 0f, 1f), new float3(0f, 1f, 0f), float3.zero);

        /// <summary>
        /// Server <c>(x, y, z)</c> onto Unity's XY plane: <c>(x, y, -z)</c>. For a 2D presentation.
        /// </summary>
        /// <remarks>
        /// <b>Height goes to <c>-Z</c>, towards the camera.</b> This is <see cref="XZPlane"/> turned
        /// 90 degrees about the X axis to face a 2D camera, which by default sits on <c>-Z</c> and
        /// looks along <c>+Z</c>. A rigid rotation keeps the orientation of the basis, so it is the
        /// same world seen from another side and the height keeps its meaning: an entity that jumps
        /// comes towards the camera. An orthographic camera therefore shows it where it was on the
        /// plane, and a perspective camera shows it a little larger. A game that wants the height
        /// on screen (a jump that moves the sprite up) maps it explicitly with the overload that
        /// takes <c>up</c>.
        /// </remarks>
        public static SnapshotSpaceMapping XYPlane =>
            new SnapshotSpaceMapping(
                new float3(1f, 0f, 0f), new float3(0f, 1f, 0f), new float3(0f, 0f, -1f), float3.zero);

        /// <summary>
        /// True when this mapping was constructed rather than left at <c>default</c>. A
        /// <c>default</c> mapping collapses every entity onto the origin, which looks like a
        /// networking failure rather than a configuration one, so callers are given a way to check
        /// and <see cref="DotsEntityView"/> substitutes <see cref="XZPlane"/>.
        /// </summary>
        public bool IsPopulated => !Right.Equals(float3.zero) || !Forward.Equals(float3.zero);

        /// <summary>Projects one planar snapshot position into world space, at height 0.</summary>
        public float3 ToWorld(float x, float y) => Origin + Right * x + Forward * y;

        /// <summary>Projects one snapshot position, with its height, into world space.</summary>
        /// <param name="x">Server <c>x</c>.</param>
        /// <param name="y">Server <c>y</c>.</param>
        /// <param name="z">Server <c>z</c>: the height of the entity's feet, 0 for a planar entity.</param>
        /// <remarks>
        /// For <c>z = 0</c> this returns the same position as <see cref="ToWorld(float, float)"/>:
        /// the height term is <c>Up * 0</c>, a zero vector, so a planar entity lands where it
        /// always did.
        /// </remarks>
        public float3 ToWorld(float x, float y, float z) => Origin + Right * x + Forward * y + Up * z;
    }
}
