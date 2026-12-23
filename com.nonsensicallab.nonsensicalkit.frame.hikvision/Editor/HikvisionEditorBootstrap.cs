using NonsensicalKit.Frame.Hikvision;
using NonsensicalKit.ScriptAnimation;
using UnityEditor;

namespace NonsensicalKit.Frame.Hikvision.Editor
{
    [InitializeOnLoad]
    static class HikvisionEditorBootstrap
    {
        static HikvisionEditorBootstrap()
        {
            PathFeatureIndexRegistry.Register<HikvisionPointIndex>();
        }
    }
}
