# Facility Range 16

- **packageId**：`CSR.FacilityRange16`
- **作者**：CSR
- **游戏版本**：1.7

## 说明

把所有「设施连接（facility linking）」的距离统一改成 16 格。

覆盖范围：任何带 CompProperties_Facility 的建筑，包括原版的工具柜、生命体征监测仪、多元分析仪，以及 Even More Linkables 全系列（数控机床、3D打印机、工业机械臂、服务器机架、电缆塔等）。不逐个列举 defName —— 用通配 xpath 匹配，所以后装的模组也自动包含。

做两件事：
1. maxDistance 一律写 16。原本没写 maxDistance 的补上 16，原本写 4 / 6 / 8 的替换成 16。
2. 删掉 mustBePlacedAdjacent。这一条是必须的：「必须贴边」的判定优先于距离判定，只要这个字段在，改成 16 也连不上远处的设施。

不改的东西：
- 不改加成数值（WorkTableWorkSpeedFactor / ResearchSpeedFactor / PowerOutputFactor 等）。
- 不改每种设施的数量上限（maxSimultaneous）。
- 不改 maxSimultaneous 为 0 的、本来就不参与连接的设施。

技术说明：纯 XML 补丁模组，无程序集。已声明 loadAfter，需要在本模组之后才定义设施的建筑才不会被本模组漏掉。

## 依赖

无（只需要本体 RimWorld）

## 安装

把本文件夹整个复制到 `RimWorld\Mods\`，启动游戏后在模组列表勾选。


## 更新记录

见 [CHANGELOG.md](CHANGELOG.md)。
