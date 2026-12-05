# Hello RimWorld

- **packageId**：`CSR.HelloRimWorld`
- **作者**：CSR
- **游戏版本**：1.7

## 说明

RimWorld 1.7 开发环境验证用模组。

用于确认三件事：
1. XML 定义能被游戏加载
2. C# 程序集能被编译并被游戏识别
3. Def 中的 thingClass 能正确指向自定义 C# 类

若在游戏内物品列表找到「测试方块」，且 Player.log 中出现 [HelloRimWorld] 日志，即表示整条开发链路通畅。

## 依赖

无（只需要本体 RimWorld）

## 安装

把本文件夹整个复制到 `RimWorld\Mods\`，启动游戏后在模组列表勾选。


## 更新记录

见 [CHANGELOG.md](CHANGELOG.md)。
