using System;
using System.IO;
using NUnit.Framework;
using UnityEditor.PackageManager;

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
    /// suite only proves that the files are present and have the expected shape in the resolved
    /// package, so a pin that silently loses them fails here instead of passing unnoticed.
    /// </para>
    /// <para>
    /// The shape check is text-level on purpose. The fixtures carry intentional out-of-range numbers
    /// such as <c>1e999</c> (overflow cases in <c>custom_fields.json</c>) that Unity's JSON parser
    /// rejects with "Number too big to be stored in double", so a full parse here would fail on valid
    /// fixtures. Replaying them with a full parser is the job of <c>com.cuvara.netcode</c>.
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

        /// <summary>
        /// Checks each file is non-empty, is one JSON object by its outer braces, and names the expected
        /// top-level members as quoted keys. No full JSON parse: see the class remarks.
        /// </summary>
        [Test]
        public void GoldenVectors_ShipTheSgl013Files()
        {
            var directory = GoldenMovementVectors.Directory;
            var expectedKeys = new (string File, string[] Keys)[]
            {
                ("movement.json", new[] { "cases" }),
                ("command_opcodes.json", new[] { "cases" }),
                ("custom_fields.json", new[] { "valid", "invalid" }),
            };

            foreach (var (name, keys) in expectedKeys)
            {
                var path = Path.Combine(directory, name);
                Assert.IsTrue(File.Exists(path), $"'{name}' is missing from '{directory}'");

                var json = File.ReadAllText(path);
                Assert.IsFalse(string.IsNullOrWhiteSpace(json), $"'{name}' is empty");

                var trimmed = json.Trim();
                Assert.IsTrue(
                    trimmed.StartsWith("{", StringComparison.Ordinal) && trimmed.EndsWith("}", StringComparison.Ordinal),
                    $"'{name}' is not a JSON object");

                foreach (var key in keys)
                {
                    Assert.IsTrue(
                        json.Contains("\"" + key + "\"", StringComparison.Ordinal),
                        $"'{name}' has no top-level \"{key}\" member");
                }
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
