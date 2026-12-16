using UnityEngine;

namespace NonsensicalKit.Simulation.Mission
{
    [CreateAssetMenu(fileName = "ObjectMoveMissionData", menuName = "NonsensicalKit/Simulation/物体移动任务 (ObjectMoveMissionData)")]
    public class ObjectMoveMissionData : ScriptableObject
    {
        public string MissionID; //任务ID
        public string TargetObjectID;
        public int RequiredQuantity; //所需数量
    }
}
