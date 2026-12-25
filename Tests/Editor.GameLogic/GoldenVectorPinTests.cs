using System;
using System.IO;
using NUnit.Framework;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Cuvara.DOTS.Tests.GameLogic
{
    /// <summary>
    /// Pins the golden-vector seam replay to <c>com.rpgmmo.shared-gamelogic</c> sgl-v0.14.0 and the
    /// fixture files that tag line ships.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The seam replays <c>movement.json</c> only (see <see cref="SimulationSeamGoldenVectorTests"/>).
    /// <c>command_opcodes.json</c> and <c>custom_fields.json</c>, added in sgl-v0.13.0, are not routed
    /// through <c>ISimulationModel</c>, so their replay stays with <c>com.cuvara.netcode</c>. This
    /// suite only proves that the files are present and well-formed in the resolved package, so a
    /// pin that silently loses them fails here instead of passing unnoticed.
    /// </para>
    /// <para>
    /// Every check is a floor, never an equality, so a later pin bump stays green while a downgrade
    /// or a shrunk fixture set fails.
    /// </para>
    /// </remarks>
    public sealed class GoldenVectorPinTests
    {
        private static readonly Version MinimumVersion = new Version(0, 14, 0);

        /// <summary>
        /// <c>movement.json</c> holds 34 cases from sgl-v0.12.0 through sgl-v0.14.0.
        /// </summary>
        private const int MinimumMovementCases = 34;

        /// <summary>Empty target type: <see cref="JsonUtility"/> accepts any JSON object and rejects the rest.</summary>
        [Serializable]
        private sealed class JsonObjectProbe
        {
        }

        [Test]
        public void SharedGameLogic_ResolvedVersion_IsAtLeast_0_14_0()
        {
            var package = PackageInfo.FindForPackageName(GoldenMovementVectors.PackageName);
            Assert.IsNotNull(package, $"package '{GoldenMovementVectors.PackageName}' is not resolved");

            // Drop any SemVer pre-release or build suffix: System.Version parses numeric parts only.
            var numeric = package.version.Split('-', '+')[0];
            Assert.IsTrue(
                Version.TryParse(numeric, out var resolved),
                $"package version '{package.version}' is not a numeric version");
            Assert.GreaterOrEqual(
                resolved,
                MinimumVersion,
                $"{GoldenMovementVectors.PackageName} resolved to {package.version}; the seam replay needs sgl-v0.14.0 or later");
        }

        [Test]
        public void GoldenVectors_ShipTheSgl013Files()
        {
            var directory = GoldenMovementVectors.Directory;

            foreach (var name in new[] { "movement.json", "command_opcodes.json", "custom_fields.json" })
            {
                var path = Path.Combine(directory, name);
                Assert.IsTrue(File.Exists(path), $"'{name}' is missing from '{directory}'");

                var json = File.ReadAllText(path);
                Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"'{name}' is empty");
                Assert.IsTrue(json.TrimStart().StartsWith("{", StringComparison.Ordinal), $"'{name}' is not a JSON object");
                Assert.DoesNotThrow(
                    () => JsonUtility.FromJson<JsonObjectProbe>(json),
                    $"'{name}' does not parse as a JSON object");
            }
        }

        [Test]
        public void MovementVectors_CountIsAtLeast34()
        {
            var cases = GoldenMovementVectors.Load();

            Assert.GreaterOrEqual(
                cases.Length,
                MinimumMovementCases,
                "movement.json shrank below its sgl-v0.14.0 case count; vectors were lost");
        }
    }
}
