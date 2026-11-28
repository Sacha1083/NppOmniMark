using System.Text;
using NppOmniMark.Core.Models;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class Utf8TruncationTests
    {
        [Fact]
        public void NeverSplitsMultiByteUtf8SequencesAtAnyBoundary()
        {
            // Mix of 1-byte ASCII, 2-byte accented, 3-byte CJK, and 4-byte emoji characters.
            const string sample = "Aé中🚀Bñ日🧪C";
            byte[] utf8 = Encoding.UTF8.GetBytes(sample);

            for (int limit = 0; limit <= utf8.Length + 2; limit++)
            {
                int safeLen = Utf8ByteHelper.AlignTruncationLength(utf8, limit);
                Assert.True(safeLen >= 0 && safeLen <= utf8.Length);
                if (limit < utf8.Length)
                {
                    Assert.True(safeLen <= limit);
                }

                string decoded = Encoding.UTF8.GetString(utf8, 0, safeLen);
                Assert.DoesNotContain('\uFFFD', decoded);
                Assert.StartsWith(decoded, sample);
            }
        }
    }
}
