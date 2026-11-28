using NppOmniMark.Core.Models;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class RgbColorAndThemeTests
    {
        [Fact]
        public void ConvertsWin32ColorRefToRgbAndHex()
        {
            int colorRef = 0x00C85A1E;
            RgbColor color = RgbColor.FromColorRef(colorRef);

            Assert.Equal((byte)0x1E, color.R);
            Assert.Equal((byte)0x5A, color.G);
            Assert.Equal((byte)0xC8, color.B);
            Assert.Equal("#1E5AC8", color.ToHex());
            Assert.Equal("#1E5AC8", color.ToString());

            Assert.Equal("#FF0000", RgbColor.FromColorRef(0x000000FF).ToHex());
            Assert.Equal("#00FF00", RgbColor.FromColorRef(0x0000FF00).ToHex());
            Assert.Equal("#0000FF", RgbColor.FromColorRef(0x00FF0000).ToHex());
        }

        [Fact]
        public void ComputesRelativeLuminanceAndEquality()
        {
            RgbColor darkBg = RgbColor.FromRgb(0x1E1E1E);
            RgbColor lightBg = RgbColor.FromRgb(0xFFFFFF);
            RgbColor pureBlack = new RgbColor(0, 0, 0);

            Assert.Equal(0.0, pureBlack.Luminance, precision: 3);
            Assert.Equal(255.0, lightBg.Luminance, precision: 3);
            Assert.True(darkBg.Luminance < 128.0);
            Assert.True(lightBg.Luminance >= 128.0);

            RgbColor duplicate = new RgbColor(0x1E, 0x1E, 0x1E);
            Assert.True(darkBg.Equals(duplicate));
            Assert.Equal(darkBg.GetHashCode(), duplicate.GetHashCode());
        }
    }
}
