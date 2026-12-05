using System.Collections.Generic;
using Verse;

namespace QualityFinisher
{
    /// <summary>
    /// 「品质不达标 → 已标记拆除 → 等待在原位补回蓝图」的临时状态。
    ///
    /// 按格子而不是按 Thing 存，是因为拆除后原建筑被销毁、重建的蓝图是一个全新的 thing，
    /// thingID 会变，只有位置是稳定的。
    ///
    /// **刻意不写 Scribe**：读写档清零的代价只是「最多多重试几轮」，不会损坏存档，
    /// 而且省掉了给 MapComponent 引入自定义存档键。这与本模组「随时可移除」的定位一致。
    /// </summary>
    public class RebuildMemory : MapComponent
    {
        private class State
        {
            /// <summary>已加拆除标记的那个建筑的 thingID；-1 表示没有待处理的拆除。</summary>
            public int pendingThingId = -1;

            /// <summary>该格子累计重建次数。</summary>
            public int attempts;
        }

        private readonly Dictionary<IntVec3, State> states = new Dictionary<IntVec3, State>();

        public RebuildMemory(Map map) : base(map)
        {
        }

        public static RebuildMemory Get(Map map)
        {
            return map?.GetComponent<RebuildMemory>();
        }

        private State StateAt(IntVec3 cell)
        {
            if (!states.TryGetValue(cell, out State state))
            {
                state = new State();
                states[cell] = state;
            }
            return state;
        }

        /// <summary>累计一次重建，返回累计次数。</summary>
        public int IncrementAttempts(IntVec3 cell)
        {
            return ++StateAt(cell).attempts;
        }

        public void ResetAttempts(IntVec3 cell)
        {
            StateAt(cell).attempts = 0;
            StateAt(cell).pendingThingId = -1;
        }

        public void MarkPending(IntVec3 cell, int thingId)
        {
            StateAt(cell).pendingThingId = thingId;
        }

        /// <summary>
        /// 拆除完成时消费标记。只有 thingID 对得上才认 —— 否则玩家手动拆掉的
        /// 同格建筑会被误判成「品质不达标」而自动重建，那就成了删不掉的东西。
        /// </summary>
        public bool TryConsumePending(IntVec3 cell, int thingId)
        {
            if (!states.TryGetValue(cell, out State state)) return false;
            if (state.pendingThingId != thingId) return false;
            state.pendingThingId = -1;
            return true;
        }
    }
}
