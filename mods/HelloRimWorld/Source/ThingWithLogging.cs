using Verse;

namespace HelloRimWorld
{
    /// <summary>
    /// 最小可用的自定义 Thing 子类。
    /// 在物品生成到地图时向日志输出一条消息，用于验证：
    /// XML 中的 thingClass 能正确解析到这个已编译的类。
    ///
    /// 说明：本类继承 Verse.Thing，属于「新增内容」而非「修改原版逻辑」，
    /// 因此不需要 Harmony。
    /// </summary>
    public class ThingWithLogging : Thing
    {
        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            Log.Message($"[HelloRimWorld] {def.defName} 已生成，坐标 {Position}。C# 链路正常。");
        }
    }
}
