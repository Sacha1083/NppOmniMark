using System;

namespace NppOmniMark.Core.Security
{
    /// <summary>
    /// Validates external links before handing them to the operating system shell.
    /// </summary>
    public static class ExternalLinkValidator
    {
        /// <summary>
        /// Checks that a URL is an absolute http, https, or mailto URI with no control characters.
        /// </summary>
        public static bool TryValidate(string rawUrl, out Uri validatedUri)
        {
            validatedUri = null;
            if (string.IsNullOrWhiteSpace(rawUrl))
                return false;

            string trimmed = rawUrl.Trim();
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c < 0x20 || c == 0x7F)
                    return false;
            }

            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri uri))
                return false;

            if (uri.IsFile || uri.IsUnc)
                return false;

            string scheme = uri.Scheme;
            if (string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(uri.Host))
                    return false;

                validatedUri = uri;
                return true;
            }

            if (string.Equals(scheme, Uri.UriSchemeMailto, StringComparison.OrdinalIgnoreCase))
            {
                // Require at least one address character after "mailto:".
                if (trimmed.Length <= Uri.UriSchemeMailto.Length + 1)
                    return false;

                validatedUri = uri;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Returns true if the URL is safe to open externally.
        /// </summary>
        public static bool IsAllowed(string rawUrl)
        {
            return TryValidate(rawUrl, out _);
        }
    }
}
