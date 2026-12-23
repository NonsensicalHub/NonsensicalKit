using NonsensicalKit.ScriptAnimation;
using UnityEngine;

namespace NonsensicalKit.Frame.Hikvision
{
    static class HikvisionPathIndexBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register()
        {
            PathFeatureIndexRegistry.Register<HikvisionPointIndex>();
        }
    }
}
