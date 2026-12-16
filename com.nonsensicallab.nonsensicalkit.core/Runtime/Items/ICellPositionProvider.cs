using UnityEngine;

namespace NonsensicalKit.Core
{
    /// <summary>
    /// 货位坐标（层/列/排/深，<see cref="Int4"/>）到位置的解析接口。
    /// 仓库实现它，堆垛机等运动组件只依赖这个接口，不依赖具体仓库包。
    /// </summary>
    public interface ICellPositionProvider
    {
        /// <summary>
        /// 解析货位坐标对应的位置。货位不存在时返回 false。
        /// </summary>
        bool TryGetCellPosition(Int4 cell, out Vector3 position);
    }
}
