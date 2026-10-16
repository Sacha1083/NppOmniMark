using System;
using System.Globalization;

namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Immutable, UI-framework-agnostic 24-bit RGB colour. Keeps the Core layer free of
    /// <c>System.Drawing</c> while still allowing conversion from Win32 <c>COLORREF</c> values.
    /// </summary>
    public readonly struct RgbColor : IEquatable<RgbColor>
    {
        /// <summary>Initializes a new colour from its components.</summary>
        public RgbColor(byte red, byte green, byte blue)
        {
            R = red;
            G = green;
            B = blue;
        }

        /// <summary>Red component.</summary>
        public byte R { get; }

        /// <summary>Green component.</summary>
        public byte G { get; }

        /// <summary>Blue component.</summary>
        public byte B { get; }

        /// <summary>
        /// Converts a Win32 <c>COLORREF</c> (layout <c>0x00BBGGRR</c>) into an <see cref="RgbColor"/>.
        /// </summary>
        /// <param name="colorRef">The raw COLORREF value returned by Scintilla or Notepad++.</param>
        public static RgbColor FromColorRef(int colorRef)
        {
            return new RgbColor(
                (byte)(colorRef & 0xFF),
                (byte)((colorRef >> 8) & 0xFF),
                (byte)((colorRef >> 16) & 0xFF));
        }

        /// <summary>Creates a colour from a packed <c>0xRRGGBB</c> value.</summary>
        /// <param name="rgb">Packed RGB value.</param>
        public static RgbColor FromRgb(int rgb)
        {
            return new RgbColor(
                (byte)((rgb >> 16) & 0xFF),
                (byte)((rgb >> 8) & 0xFF),
                (byte)(rgb & 0xFF));
        }

        /// <summary>
        /// Relative luminance approximation (ITU-R BT.601), in the range [0, 255].
        /// Used to infer whether a background colour is dark.
        /// </summary>
        public double Luminance
        {
            get { return (0.299 * R) + (0.587 * G) + (0.114 * B); }
        }

        /// <summary>Returns the CSS hexadecimal representation (<c>#RRGGBB</c>).</summary>
        public string ToHex()
        {
            return "#" + R.ToString("X2", CultureInfo.InvariantCulture)
                       + G.ToString("X2", CultureInfo.InvariantCulture)
                       + B.ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <inheritdoc />
        public bool Equals(RgbColor other)
        {
            return R == other.R && G == other.G && B == other.B;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is RgbColor && Equals((RgbColor)obj);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            return (R << 16) | (G << 8) | B;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return ToHex();
        }
    }
}
