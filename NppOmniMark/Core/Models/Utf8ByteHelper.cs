using System;

namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Helpers for truncating raw UTF-8 byte buffers without splitting multi-byte sequences.
    /// </summary>
    public static class Utf8ByteHelper
    {
        /// <summary>
        /// Returns a byte length at or below <paramref name="maxBytes"/> that ends on a valid UTF-8 code point boundary.
        /// </summary>
        public static unsafe int AlignTruncationLength(byte* bytes, int totalLength, int maxBytes)
        {
            if (bytes == null || totalLength <= 0 || maxBytes <= 0)
                return 0;

            if (totalLength <= maxBytes)
                return totalLength;

            int cut = maxBytes;
            // If the first dropped byte is a continuation byte (10xxxxxx), walk back past its lead byte.
            if ((bytes[cut] & 0xC0) == 0x80)
            {
                int stepped = 0;
                while (cut > 0 && stepped < 4 && (bytes[cut - 1] & 0xC0) == 0x80)
                {
                    cut--;
                    stepped++;
                }

                if (cut > 0 && (bytes[cut - 1] & 0xC0) == 0xC0)
                {
                    cut--;
                }
            }

            return cut;
        }

        /// <summary>
        /// Managed overload of <see cref="AlignTruncationLength(byte*, int, int)"/> for testing and array inputs.
        /// </summary>
        public static unsafe int AlignTruncationLength(byte[] bytes, int maxBytes)
        {
            if (bytes == null || bytes.Length == 0 || maxBytes <= 0)
                return 0;

            fixed (byte* ptr = bytes)
            {
                return AlignTruncationLength(ptr, bytes.Length, maxBytes);
            }
        }
    }
}
