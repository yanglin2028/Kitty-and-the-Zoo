# Kitty and the Zoo ／ 小猫拯救动物园

> **「同一处景物，翻过来才是答案。」**
> *Flip the world, and the same zoo exhibit becomes the answer.*

Unity 2D 双世界翻转解谜 · Unity 2022.3 LTS / C# / Built-in 渲染管线 · Windows & macOS · 两关完整可玩

![袋鼠区·异世界视角](Screenshots/09-袋鼠区.png)

> **▶ 演示视频**：[B 站在线观看 · 3 分 10 秒](https://www.bilibili.com/video/BV14QCxz1EVc/)
> 招聘与技术评审通常不会在本机装 Unity 跑工程，视频是第一落点。B 站可直接播放，无需下载。
> 需要原始画质文件：[完整录屏下载（1.0 GB，Release 附件）](https://github.com/yanglin2028/Kitty-and-the-Zoo/releases/download/v2.0.0/KittyAndTheZoo-DemoVideo.mp4)

---

## 这是一个什么游戏

一只生活在动物园里的橘白色小猫 Kitty，在闭园后的夜里看见一只陌生的黑猫 Vex 叼走了熊猫幼崽。她追进广场地洞，发现了一条**只有自己看得见**的通道——通道的另一头，是同一座动物园**上下倒置**的镜像。

**Overview (EN).** *Kitty and the Zoo* is a 2D dual-world puzzle platformer built in Unity. The zoo and its upside-down mirror share one set of x-coordinates, separated by the horizon. You play a stray cat whose only two options are: use the cat's body (jump, crouch, swipe, meow) — or flip the whole level and let gravity do the rest. Every puzzle has one piece of evidence hidden in the half of the world you cannot currently see, so flipping is never optional.

| | |
|---|---|
| 类型 | 逻辑 / 机关解谜，横版 2D |
| 单局时长 | 约 10 分钟（两关） |
| 美术与音效 | 66 张精灵 + 9 个音效，**全部由脚本程序化生成**，无第三方素材 |
| 验证方式 | 命令行无头自检，不打开编辑器也能把两关完整解法跑一遍 |

---

## 一、核心机制：全部玩法由一条规则推出来

按 `F` 翻转时，系统同时做三件事：**切换哪一侧世界是实体**、**`Physics2D.gravity.y` 取反**、**全屏闪光换色**。玩家看到的是"天花板变成了脚下的地面"，代码里只是改了一个数字。

| 世界规则 | 实现 | 玩家看到 |
|---|---|---|
| 每个物体都有世界归属 | `WorldSide`：`Both` / `NormalOnly` / `MirrorOnly` | 翻过去以后，有的东西还在，有的消失了 |
| 翻转一定同时做三件事 | 切实体世界 + 重力取反 + 全屏闪光 | 画面一闪，天地对调 |
| "上"永远由重力推导 | `MirrorMath.UpSign()`（`GameConfig.cs`）从重力取符号 | 猫在异世界倒着站，操作手感完全一致 |

第三条是整个系统能成立的关键：跳跃、落地、蹲下、弹跳**全部**走 `UpSign()`，所以翻转不需要任何"镜像分支代码"。猫的身体就是一套解谜动词——走跑、跳（`v=12.4`，约 2.4 格）、蹲（碰撞盒 0.92→0.44，钻 0.7 格高的排水管）、挥爪（半径 1.6 格）、喵叫（半径 5 格，让隐藏痕迹显形）。数值刻意配成"**刚好不够**"：跳不上 3 格的台子不是手感问题，而是提示你——方向不对。

---

## 二、技术亮点（都能在仓库里点开验证）

| 亮点 | 说明 | 代码位置 |
|---|---|---|
| **双世界镜像，零分支** | 重力符号是唯一的"世界状态"，所有纵向逻辑自动取反；另一侧世界保留为半透明幽灵、关闭碰撞体，玩家可以抬头预判落点 | `World/WorldManager.cs`、`Core/GameConfig.cs` |
| **关卡数据与逻辑彻底分离** | 关卡写成 `LevelDef` 数据（地砖 / 实体 / 谜题），`LevelBuilder` 运行时现场构建；也可以"烘"进 `.unity` 场景做可视化编辑，`BakedLevel` 标记让运行时接管手改过的对象 | `World/LevelData.cs`、`LevelBuilder.cs`、`Editor/SceneBaker.cs` |
| **谜题框架可增量生产** | 五种谜题组件（观察找物 / 数字锁 / 推石块 / 顺序排列 / 限时拉杆）统一继承 `PuzzleBase`，每帧轮询成员状态——世界整体切换时不会像事件驱动那样丢事件 | `Puzzles/*` |
| **程序化美术与音频管线** | 精灵、九宫格 UI、音效全部脚本生成，附逐张断言（RGBA、尺寸、留透明边、可平铺接缝为 0）；缺资源时 `SpriteBank` 画圆形替身、`AudioBank` 现场合成，游戏永不因资源缺失崩溃 | `Art/SpriteBank.cs`、`Audio/AudioBank.cs`、`Editor/AssetSetup.cs` |
| **无头自检** | `-batchmode -executeMethod KittyZoo.SmokeTest.Run` 把两关搭起来并跑完整解法，逐项断言翻转、谜题、救援、存档、贴图引用 | `Editor/SmokeTest.cs` |
| **三级提示，不剧透** | 卡关 35 / 75 秒自动推进，或按 `H` 主动要：L1 给方向、L2 给空间关系、L3 才给坐标 | `Puzzles/PuzzleBase.cs` |

设计上的一个刻意取舍：**关卡数据写在 C# 里而不是 ScriptableObject**，换来"打开工程按 Play 就能跑、不依赖 Inspector 连线"。

---

## 三、团队与我做了什么

两人小组项目，我负责程序与内容管线，谜题设计由搭档完成。写清楚是因为团队项目里"个人贡献"最容易被误读。

| 角色 | 负责内容 |
|---|---|
| **杨林** | Unity 工程架构、双世界镜像机制、谜题框架、关卡构建与烘焙工具、无头自检、程序化美术与音效管线、UI 与 HUD |
| 张圣岳 | 谜题设计卡、关卡谜题编排与难度曲线 |

---

## 四、跑起来

| 项目 | 要求 |
|---|---|
| Unity | **2022.3 LTS**（本工程用 2022.3.62f2c1 验证；更高版本打开会提示升级，确认即可） |
| 渲染管线 | Built-in（不依赖 URP） |
| 分辨率 | 1920 × 1080 窗口模式，UI 用 CanvasScaler 自适应 |
| 平台 | Windows / macOS |

1. Unity Hub → `Add` → 选择本文件夹 `KittyAndTheZoo`。
2. 打开工程，双击 `Assets/Scenes/CoreLevel.unity`。
3. 按 **Play**。场景里已烘好第一关，可直接在 Scene 视图里拖动、替换、删除。

菜单 **KittyZoo** 提供：一键应用项目设置、修正美术/音频导入设置、生成可编辑关卡场景（熊猫馆 / 袋鼠区）、重建空场景、跑自检。

```text
# 命令行自检（CI 里可直接用）
Unity.exe -batchmode -nographics -quit -projectPath <工程> -executeMethod KittyZoo.SmokeTest.Run
```

---

## 五、操作

| 按键 | 动作 |
|---|---|
| `A` `D` / `←` `→` | 左右走动（速度 6.4 单位/秒） |
| `空格` / `W` | 跳跃 |
| `S` / `↓` | 蹲下，钻过排水管 |
| `E` | 挥爪互动：拨数字盘、拉拉杆、踩铁板、进笼子 |
| `Q` | 喵叫，让隐藏痕迹显形 |
| `F` | **把世界翻过来**（冷却 0.30 秒） |
| `H` | 要一条提示 |
| `C` | X / Y 坐标与坐标轴的显示开关 |
| `R` / `Esc` | 重来本关 / 暂停 |

---

## 六、两关与谜题

### 第一关 · 熊猫馆（观察找物 → 数字锁）

对着地面按 `Q` 在 x≈7 / 9.5 找到两处痕迹 → 按住 `S` 钻过排水管 → 木牌给出「竹子 3 捆」「喂食牌 4 道印子」→ 按 `F` 翻到异世界读第三位 **1**，顺手拿天花板上的第三处痕迹（x≈27）→ 三处齐了闸门升起 → 把三个数字盘拨成 **3-4-1** → 救出飞云。

### 第二关 · 袋鼠区（双界配合 → 时序）

草坡上 `Q` 出两处落点，第三处要从异世界天花板**往下跳** → 顶住石块推走，铁板贴在**异世界天花板上**，翻过去用头顶着推 → 断崖两界都断，靠异世界的弹跳蘑菇（`v=17`，约 4.5 格）弹到倒挂树冠上接力 → 四块踏板按「正常 → 异世界 → 正常 → 异世界」踩，每步限时 12 秒 → 救出袋鼠。

掉出世界会自动送回出生点，谜题进度不丢。

---

## 七、代码结构

```
Assets/Scripts/                        （53 个 .cs，无第三方依赖）
  Core/      GameConfig  全局数值与配色（重力、跳跃、翻转冷却、UpSign）
             GameManager 流程、救援、存档、HUD/菜单调度、GameBootstrap 运行时入口
  World/     LevelData / LevelLibrary / LevelBuilder / BakedLevel
             WorldManager（翻转）/ WorldRoot（实体与幽灵）/ CameraRig / Backdrop / Parallax
  Player/    CatController（移动/跳跃/蹲/重力自适应）、CatInteractor（挥爪、喵叫）
  Entities/  Dial · Lever · PressurePlate · Gate · Cage · HiddenSpot · SignPost
             PushableBlock · BouncePad（方向绑 UpSign）· VexActor · Portal · Burrow
  Puzzles/   PuzzleBase + 五种谜题组件（含 PuzzleKind.Finale 终局）
  UI/        UiKit · HudController · MenuController · CoordinateHud
  Art/ Audio/  SpriteBank · AudioBank（缺资源自动降级）
  Editor/    ProjectSetup · AssetSetup · SceneBaker · SmokeTest
```

---

## 八、美术与音频：程序化，而不是拼素材

`Assets/Resources/Art/` 下 66 张 PNG、`Assets/Resources/Audio/` 下 9 个 WAV，全部由 Python + Pillow 脚本生成（4 倍超采样后 LANCZOS 缩放，统一 RGBA、统一描边）。约定写死在生成脚本里，所以 66 张图的描边宽度、光源方向、色板天然一致：

- 扁平矢量卡通，描边固定 `#2A2233`（**不用纯黑**，缩小时不发脏），光源一律左上，精灵内部不放任何文字
- **色温对立**：正常世界落在暖黄区间，异世界落在紫蓝区间——玩家不看左下角徽标，也能一眼判断自己在哪一侧
- 导入设置由 `AssetSetup` 每次打开编辑器时自动校正（Sprite / 128 PPU / 不压缩 / 无 mipmap）
- 可平铺图的生成脚本带接缝断言（相邻像素差必须为 0），否则直接报错不出图

**AI 的使用边界**：文生图（ImageGen）只用于角色设定与场景概念图，作为文档配图与设计依据，**不进游戏包**；进包的资产一律脚本生成，因为要的是可复现、可批量、可验收。

---

## 九、自检与验证

| 手段 | 结果 |
|---|---|
| 命令行无头自检 `SmokeTest.Run` | 两关完整解法逐项断言通过 |
| Unity 2022.3 批处理导入 + 打包 | `Build Finished, Result: Success` |
| 实机运行期状态诊断 | `mode=Mirror gravity=32 catFlipY=True normalSolid=False mirrorSolid=True` |
| 资源接入检查 | 新增场景道具均为真资源，未回落为程序替身 |

自检覆盖：关卡结构、翻转时重力与实体/幽灵互换、喵叫只揭开当前世界的痕迹、数字锁与错误码、推石块压板、双界顺序踩板、弹跳抛物线越崖、闸门与笼子、救援与存档、坐标面板，以及"烘好的场景里没有丢失的贴图引用"。

---

## 十、已知取舍

- **只做了两关。** 火烈鸟湖（镜像对称队形）与猎豹区（限时时序）的谜题组件已在 `Puzzles/` 实现并跑过自检，只差在 `LevelLibrary.cs` 里再写一个 `LevelDef`——关卡内容与谜题逻辑是分开的，这是刻意的架构选择。
- 排水管只在正常世界存在，理论上能"翻过去再翻回来"绕过，不影响通关。
- 弹跳蘑菇只在异世界一侧；先踩再翻会被弹向错误方向，掉出世界自动重生，算一次手滑而非卡死。
- 烘进场景的那一关，异世界是正常世界的镜像副本；手改正常世界后用菜单重新烘一次即可同步。

---

## 十一、截图

| | |
|---|---|
| ![熊猫馆](Screenshots/08-熊猫馆.png) | ![异世界](Screenshots/10-异世界.png) |
| 熊猫馆：喵叫显形、对话与 HUD | 异世界：地面在天上，坐标轴标注地平线 |

更多 1920×1080 实机截图在 `Screenshots/`（`AutoScreenshot.cs` 支持命令行自动截图，不带参数时不影响游戏行为）。

---

*《游戏设计基础》课程项目。文中角色、展馆与关卡以大连森林动物园实景为原型。*
