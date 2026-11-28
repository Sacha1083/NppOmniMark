namespace NppOmniMark.Core.Models
{
    /// <summary>
    /// Virtual HTTPS host names served offline by WebView2.
    /// </summary>
    public static class PreviewHosts
    {
        public const string AssetsHostName = "npp-markdown.local";
        public const string WorkspaceHostName = "npp-workspace.local";
        public const string AssetsBaseUrl = "https://" + AssetsHostName + "/";
        public const string WorkspaceBaseUrl = "https://" + WorkspaceHostName + "/";
        public const string EntryPageUrl = AssetsBaseUrl + "index.html";
    }
}
