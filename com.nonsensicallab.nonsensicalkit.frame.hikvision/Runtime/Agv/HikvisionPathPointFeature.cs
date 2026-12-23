using System;
using NonsensicalKit.ScriptAnimation;
using UnityEngine.Scripting.APIUpdating;

namespace NonsensicalKit.Frame.Hikvision
{
    /// <summary>海康地图点位。挂在 PathNode 模块袋里，路网核心不引用本类型。</summary>
    [Serializable]
    [MovedFrom(true, "HikvisionAgv", "HikvisionAgv.Runtime")]
    [PathNodeFeatureMenu("海康点位映射")]
    public sealed class HikvisionPathPointFeature : IPathNodeFeature
    {
        public string MapId;
        public int PointId;
        public float MapX;
        public float MapY;
        public int AllDir;
        public float Width;
        public float Height;
        public int RoadProperty;
    }
}
