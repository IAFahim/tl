using Studio.Authoring;

namespace Tl.Unity.Editor.Studio
{
    public sealed class TlTimelineJsonExport : IJsonExport
    {
        public string Id => "com.tl.unity.timeline";
        public string DisplayName => "Tl timelines and scene";
        public bool CanExport => TlExport.CanExport;
        public void Write(string directory) => TlExport.Write(directory);
    }
}
