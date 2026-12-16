# 太阳鼓 · 雨林文化体验空间

这是「太阳鼓」Unity 场景的工程文档。场景从溪岸的一面太阳鼓展开，沿溪可见吊脚楼与女神像，向东进入文化展区和制鼓工坊，楼后的小路通往仪式广场。

![开场机位，从溪岸太阳鼓望向雨林聚落](PreviewScreenshots/Camera_A_Opening.png)

[27 秒场景短片](PreviewScreenshots/SunDrum_Amber.mp4) · [全场景鸟瞰](PreviewScreenshots/Camera_World_Aerial.png) · [美术升级前后对照](PreviewScreenshots/BeforeAfter/)

## 场景导览

| 区域 | 实拍机位 | 编辑时关注的对象 |
| --- | --- | --- |
| A · 溪岸 | [开场](PreviewScreenshots/Camera_A_Opening.png) | 太阳鼓、鼓架、溪岸前景 |
| B · 雨林聚落 | [吊脚楼与女神像](PreviewScreenshots/Camera_B_Goddess.png) | 木桥、瀑布、楼梯与石像岩台 |
| C1 · 文化展区 | [展区全景](PreviewScreenshots/Camera_C_Culture.png) | 服饰、饮食与传统器物的陈列 |
| C2 · 制鼓工坊 | [工坊](PreviewScreenshots/Camera_C_DrumWorkshop.png) | 木作、晒皮架、鼓坯与成鼓 |
| D · 仪式广场 | [广场全景](PreviewScreenshots/Camera_D_PlazaOverview.png) | 万神柱、太阳鼓及参与者站位 |

## 在 Unity 中打开场景

1. 在 Unity Hub 中选择含有 `Assets`、`Packages` 和 `ProjectSettings` 的完整工程目录。工程使用 Unity **2022.3.62f3c1** 和 URP **14.0.12**。本仓库提供配套文档与预览。
2. 打开 `Assets/SunDrumProject/Scenes/SunDrum_MainWorld.unity`，在 Game 视图选择 16:9，点击 Play 查看风动、流水和环境粒子。
3. 通过 **Tools → Sun Drum Project → Preview Cameras** 切换区域。编辑模式下切换会移动主相机，保存场景前请点「回到开场」。

## 工程文档

| 我想做什么 | 从这里开始 |
| --- | --- |
| 了解空间布局、动线与交互预留位置 | [工程说明](ProjectDocumentation/工程说明.md) |
| 按中文名称找到 Hierarchy 中的物件 | [中英文对象索引](ProjectDocumentation/对象索引.md) · [完整层级表](ProjectDocumentation/Hierarchy.tsv) |
| 调整光照、镜头、材质和环境总控 | [暖金雨林编辑手册](ProjectDocumentation/暖金雨林美术升级.md) |
| 修改溪流、地形、花簇或粒子 | [地形与水道](ProjectDocumentation/地形升级.md) · [梦幻植物](ProjectDocumentation/梦幻植物.md) · [环境粒子](ProjectDocumentation/环境粒子.md) |
| 查看模型造型、对比修改效果 | [模型实拍](PreviewScreenshots/Models/) · [同机位对照](PreviewScreenshots/BeforeAfter/) |
| 核对保存场景时的验证结果 | [引用检查](ProjectDocumentation/Validation.txt) · [Play Mode 记录](ProjectDocumentation/PlayMode.txt) · [渲染与路径抽测](ProjectDocumentation/RenderSurvey.txt) |
