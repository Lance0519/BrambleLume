using Bramblelume.Core;
using NUnit.Framework;

namespace Bramblelume.Editor.Tests
{
    /// <summary>
    /// EditMode contract tests enforcing Bramblelume's standardized SemVer + BuildNumber
    /// single-source-of-truth versioning policy across UI, Changelogs, and Android builds.
    /// </summary>
    public class BramblelumeVersionTests
    {
        [Test]
        public void DerivedVersionStrings_MatchSingleSemVerSource()
        {
            string expectedSemVer = $"{BramblelumeVersionInfo.Major}.{BramblelumeVersionInfo.Minor}.{BramblelumeVersionInfo.Patch}";
            string expectedCurrent = $"v{expectedSemVer}";
            string expectedWithBuild = $"{expectedCurrent} (Build {BramblelumeVersionInfo.BuildNumber})";

            Assert.AreEqual(expectedSemVer, BramblelumeVersionInfo.SemanticVersion);
            Assert.AreEqual(expectedCurrent, BramblelumeVersionInfo.CurrentVersion);
            Assert.AreEqual(expectedWithBuild, BramblelumeVersionInfo.VersionWithBuild);
            Assert.IsTrue(BramblelumeVersionInfo.VersionFooter.StartsWith(expectedWithBuild));
            Assert.IsTrue(BramblelumeVersionInfo.ChangelogHeader.Contains(expectedCurrent));
            Assert.IsTrue(BramblelumeVersionInfo.ChangelogBuildHint.Contains(expectedCurrent));
            Assert.IsTrue(BramblelumeVersionInfo.ChangelogBuildHint.Contains($"BUILD {BramblelumeVersionInfo.BuildNumber}"));
        }

        [Test]
        public void ValidateVersionConsistency_PassesWithCurrentReleaseAtTop()
        {
            bool valid = BramblelumeVersionInfo.ValidateVersionConsistency(out string error);
            Assert.IsTrue(valid, $"Version consistency failed: {error}");
            Assert.AreEqual(BramblelumeVersionInfo.CurrentVersion, BramblelumeVersionInfo.Releases[0].Version);
        }

        [Test]
        public void FormatArtifactFileName_ProducesStandardizedAabAndApkNames()
        {
            string expectedAab = $"Bramblelume_v{BramblelumeVersionInfo.SemanticVersion}_vc{BramblelumeVersionInfo.BuildNumber}.aab";
            string expectedApk = $"Bramblelume_v{BramblelumeVersionInfo.SemanticVersion}_vc{BramblelumeVersionInfo.BuildNumber}.apk";

            Assert.AreEqual(expectedAab, BramblelumeVersionInfo.FormatArtifactFileName("aab"));
            Assert.AreEqual(expectedApk, BramblelumeVersionInfo.FormatArtifactFileName(".apk"));
        }

        [Test]
        public void TryParseSemVer_ParsesValidTagsAndRejectsMalformed()
        {
            Assert.IsTrue(BramblelumeVersionInfo.TryParseSemVer("v1.0.2", out int maj, out int min, out int pat));
            Assert.AreEqual(1, maj);
            Assert.AreEqual(0, min);
            Assert.AreEqual(2, pat);

            Assert.IsTrue(BramblelumeVersionInfo.TryParseSemVer("2.10.0", out maj, out min, out pat));
            Assert.AreEqual(2, maj);
            Assert.AreEqual(10, min);
            Assert.AreEqual(0, pat);

            Assert.IsFalse(BramblelumeVersionInfo.TryParseSemVer("1.0", out _, out _, out _));
            Assert.IsFalse(BramblelumeVersionInfo.TryParseSemVer("", out _, out _, out _));
            Assert.IsFalse(BramblelumeVersionInfo.TryParseSemVer("v1.-1.0", out _, out _, out _));
        }
    }
}
