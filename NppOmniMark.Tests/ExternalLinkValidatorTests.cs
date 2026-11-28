using NppOmniMark.Core.Security;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class ExternalLinkValidatorTests
    {
        [Theory]
        [InlineData("https://github.com/Sacha1083/NppOmniMark")]
        [InlineData("http://example.com/docs?q=1#top")]
        [InlineData("mailto:user@example.com")]
        [InlineData("  https://example.org/path  ")]
        public void AllowsSafeExternalSchemes(string url)
        {
            Assert.True(ExternalLinkValidator.TryValidate(url, out var uri));
            Assert.NotNull(uri);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("file:///C:/Windows/System32/cmd.exe")]
        [InlineData(@"\\attacker.example\share\payload.exe")]
        [InlineData(@"C:\Windows\System32\calc.exe")]
        [InlineData("cmd.exe")]
        [InlineData("javascript:alert(1)")]
        [InlineData("ms-msdt:/id PCWDiagnostic")]
        [InlineData("data:text/html,<script>alert(1)</script>")]
        [InlineData("mailto:")]
        [InlineData("https://example.com/\r\ninjected")]
        public void BlocksUnsafeOrLocalUris(string url)
        {
            Assert.False(ExternalLinkValidator.IsAllowed(url));
        }
    }
}
