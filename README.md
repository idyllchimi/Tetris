# Tetris（C# 大作业 · .NET 10 · WinForms）

一个基于 C#、.NET 10 (LTS) 和 WinForms 的俄罗斯方块游戏。游戏逻辑与界面渲染分离，核心逻辑由 xUnit 单元测试覆盖；支持高分 XML 持久化、基于“随机种子 + 操作序列”的录制与回放，以及暂停、倍速和异常降级。

## 功能概览

- **声音**：方块落定时播放短促的敲击声，消行时叠加一次上行提示音。对局和回放期间循环播放原创电子乐，暂停后继续可从原处接着听。

- **核心玩法**：12 列 × 16 行棋盘，7-Bag 方块生成，碰撞检测、旋转（简化踢墙）、左右移动、软降、硬降、锁定、连续消行、换块和游戏结束判定。
- **计分与等级**：一次消除 `k` 行得 `100 × k` 分；每累计消除 10 行升 1 级，下落间隔从 500ms 起，每级加快 40ms，最快 100ms。
- **界面**：棋盘、当前方块、幽灵落点、下一个方块、十六进制分数、等级、已消行数、最高分和状态栏；支持暂停、游戏结束覆盖层和窗口缩放。
- **高分**：XML 保存在本地，启动时自动读取；只写入严格更高的分数，损坏、被占用、只读目录等情况不会中断游戏。
- **回放**：记录种子和逐帧操作，支持保存/读取、暂停、1×/2×/4× 倍速和回放结束冻结；文件损坏或缺失时只提示，不崩溃。
- **稳定性**：输入长按去抖、失焦清理按键、游戏结束/暂停状态守卫，以及存档和回放读写的异常降级。

## 环境要求

- Windows 10 / 11（x64）
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（LTS）
- Visual Studio 2026（可选，工作负载：**.NET 桌面开发**）
- Git for Windows（可选）

## 项目结构

```text
Tetris.slnx
├── Directory.Build.props       # 公共编译设置
├── Tetris.Core/                # 类库：游戏逻辑，零 UI 依赖
│   ├── Board.cs                # 12×16 棋盘、碰撞检测、锁定、消行
│   ├── Piece.cs                # 七种方块、旋转、PieceFactory（7-Bag）
│   ├── gameengine.cs           # 游戏循环、计分、等级、行数、种子与帧号
│   ├── GameRules.cs            # 等级与下落速度规则
│   ├── HighScoreStore.cs       # 高分 XML 读写与异常降级
│   └── replay.cs               # 录制、JSON 存取、ReplayPlayer
├── Tetris.Core.Tests/          # xUnit 单元测试，仅引用 Core
│   ├── BoardTests.cs
│   ├── PieceFactoryTests.cs
│   ├── GameRulesTests.cs
│   ├── HighScoreStoreTests.cs
│   └── ReplayTests.cs
└── Tetris.UI/                  # WinForms 界面、输入、声音和流程编排
    ├── Audio/                  # 原创合成的 WAV 音频，随构建和发布复制
    ├── GameAudio.cs            # 控制配乐和两种音效
    ├── MainForm.cs             # 窗体编排：输入→引擎、定时器、暂停、高分、回放
    ├── MainForm.Designer.cs
    ├── BoardRenderer.cs        # 棋盘/方块/幽灵块/覆盖层绘制
    ├── BoardPanel.cs           # 棋盘控件，只画快照
    ├── NextPiecePanel.cs       # 下一个方块面板
    ├── StatsPanel.cs           # 分数/等级/消行/最高分/帧号/状态
    ├── GameSnapshot.cs         # 游戏状态快照，可脱离界面创建和复制
    └── Theme.cs                # 配色与圆角绘制
```

## 构建、测试与运行

在仓库根目录执行：

```powershell
dotnet build Tetris.slnx
dotnet test Tetris.Core.Tests/Tetris.Core.Tests.csproj
dotnet run --project Tetris.UI/Tetris.UI.csproj
```

当前状态：整个解决方案 **0 错误、0 警告**；核心测试共 **24 项通过**。

## 发布（dotnet publish）

`publish/` 已在 `.gitignore` 中忽略，发布产物不要提交进仓库。

### 方式一：自包含发布（推荐交作业）

目标机不需要安装 .NET 10：

```powershell
dotnet publish Tetris.UI/Tetris.UI.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64-selfcontained
```

产物入口：`publish/win-x64-selfcontained/Tetris.UI.exe`。整个目录约 109 MB，可直接压缩提交。

### 方式二：框架依赖发布（体积小）

目标机需要安装 **.NET 10 Desktop Runtime**：

```powershell
dotnet publish Tetris.UI/Tetris.UI.csproj -c Release -r win-x64 --self-contained false -o publish/win-x64
```

产物入口：`publish/win-x64/Tetris.UI.exe`。

`Tetris.Core` 会作为依赖自动进入发布目录，不需要单独发布 Core 或测试项目。

## 操作说明

启动后进入首页。点击按钮或用 ↑、↓ 选择，按回车确认。选择「对局回放」可打开已保存的单人 JSON 录像。

首页、单人、双人和回放界面均可点击右上角「设置」或按 `F2`。打开窗口会暂停进行中的对局或回放，关闭后恢复原状态。选择「应用设置」后，本次运行期间保留以下选项。

- 全部静音，默认关闭。对局中也可按 `M` 快速切换。
- 自动回放保留上限，默认 20 条，可选 10～50 条。降低上限时会清理超出的最早记录。
- 分数显示，默认十六进制，可切换为十进制。当前分、最高分、回放和双人得分同步切换，存档数值不变。

按 `H` 返回首页，当前对局结束。单人局中途返回前可按 `S` 保存录像。

### 本地双人对战

两块棋盘使用相同的方块序列，按各自消行数升级。先堆到顶的一方落败，同一次时钟更新内双方都堆到顶则平局。按 `P` 暂停或继续，按 `R` 重开。双人模式独立结算，不写入单人最高分或回放。

| 玩家 | 左右移动 | 旋转 | 软降 | 硬降 |
|---|---|---|---|---|
| 左侧玩家一 | A / D | W | S | 空格 |
| 右侧玩家二 | ← / → | ↑ | ↓ | 回车 |

### 清屏作弊码

对局中依次按下 `↑ ↑ ↓ ↓ ← ← → →`。双人左侧玩家使用 `W W S S A A D D`。每次按键后松开，长按只计一次。完成后本方棋盘清除所有已落定方块，播放礼花，当前分数乘以 10。零分仍为零，最高为 2,147,483,647 分。活动块、预告块、等级与消行数保留。单人回放可重现清屏，乘以 10 后的成绩参与单人最高分统计。

### 单人游戏与回放

| 按键 | 功能 |
|---|---|
| `←` / `→` | 左移 / 右移（长按连续移动） |
| `↑` 或 `X` | 顺时针旋转 |
| `↓` | 软降（长按连降） |
| `空格` 或 `Enter` | 硬降（直接落底并锁定） |
| `P` 或 `Esc` | 暂停 / 继续 |
| `R` | 重新开始（新的一局、新种子） |
| `O` | 打开回放文件（`.json`） |
| `S` | 另存当前这一局的回放 |
| `1` / `2` / `4`（仅回放） | 切换 1× / 2× / 4× 倍速 |
| `空格` / `P`（仅回放） | 暂停 / 继续播放 |
| `Esc`（仅回放） | 退出回放，保留最后画面 |

> 暂停不推进帧号；回放模式下普通移动/旋转输入被忽略，只响应暂停、倍速、退出和换文件。

## 游戏规则

- 游戏区域：**12 列 × 16 行**。
- 计分：一次消除 `k` 行得 **`100 × k`** 分（单行 100，双行 200，三行 300，四行 400）。
- 等级：每累计消除 **10 行**升 1 级。
- 下落速度：1 级每 **500ms** 下落一格，每升 1 级加快 **40ms**，最快 **100ms**。
- 界面显示：分数（十六进制 `0xC8` 或十进制 `200`）、等级、已消行数、最高分、帧号、当前状态，以及「下一个方块」预览。
- 游戏结束：新方块无法在出生位置放置时判定结束。

## 高分持久化

- 使用 `HighScoreStore` 以 **XML** 保存一条历史最高分，程序启动时自动读取。
- 存档路径：`%LOCALAPPDATA%\Tetris\highscore.xml`。
- 只有严格更高的分数才覆盖历史记录；平分不写入。
- 异常降级行为：
  - 存档**不存在**：视为 0 分，正常启动；
  - 存档**损坏**：捕获解析异常，回退为 0 分，界面显示错误信息，不闪退；
  - 文件**被占用**或**目录只读**：本次保存失败但不中断游戏，界面给出提示。
- XML 根元素为 `<HighScore>`，包含 `Score`、`Lines`、`Level`、`AchievedAt`、`Version`。
- 回放不会更新高分记录。

## 录制与回放

采用“随机种子 + 操作序列”的事件回放，不保存每帧棋盘快照。

- **录制**：`ReplayRecorder` 在玩家操作后记录 `(FrameNumber, PlayerAction)`；`Seed` 来自 `GameEngine`。
- **保存**：`GameReplay.TrySaveToFile(path, out error)`，JSON 格式，先写临时文件再替换；失败返回错误信息。
- **读取**：`GameReplay.TryLoadFromFile(path, out error)`，检查版本、文件大小、操作数、帧号和未知操作；损坏/缺失文件只提示，不崩溃。
- **回放**：`ReplayPlayer` 用同一个 seed 重建 `GameEngine`，按帧应用操作并推进 `Tick()`；支持 `IsPaused`、`Speed` 和 `TickIntervalMs`。
- **时间轴**：一次下落 `Tick` 记一帧；`GameEngine.Tick()` 内部自增 `CurrentFrame`，UI 不手动修改。
- **自动保存**：游戏结束时保存到 `%LOCALAPPDATA%\Tetris\replays\replay-<时间>-seed<种子>.json`；`S` 可另存到任意位置。
- **状态快照**：`GameSnapshot.Capture(engine)` 复制棋盘、当前块、预告块、分数和帧号，面板只绘制快照；`Clone()` 用于暂停/回放结束后的冻结画面。
- **结束判定**：录像最后一帧的操作发生在 `FinalFrame` 上，`ReplayPlayer.Advance()` 先应用本帧操作再 Tick，UI 会在该帧多走一帧后再停止，避免播放提前结束。

回放文件示例：

```json
{
  "version": 1,
  "seed": 123456,
  "tickIntervalMs": 500,
  "recordedAt": "2026-12-02T11:00:00",
  "actions": [
    { "frameNumber": 0, "action": "MoveLeft" },
    { "frameNumber": 3, "action": "Rotate" },
    { "frameNumber": 9, "action": "HardDrop" }
  ],
  "finalScore": 1200,
  "finalFrame": 42
}
```

## 异常处理与稳定性

- 高分和回放均使用 `Try*` API，不把预期异常抛给 UI；失败只更新状态栏提示。
- 高分和回放都采用临时文件 + 替换的原子保存方式，减少写一半留下损坏文件的风险。
- 回放加载会限制文件大小和操作数，拒绝负帧号、未知操作和过新版本。
- 方向键/软降使用重复定时器，避免系统自动重复造成节奏抖动；窗口失焦、暂停、游戏结束时会清空按键状态。
- 窗口使用 `MinimumSize` 和实时 `LayoutUi()` 适配缩放；棋盘和侧栏按可用区域重新计算。
- 未实现网络对战，因此不涉及断线重连。

## 单元测试

`Tetris.Core.Tests` 使用 xUnit，当前 **24 项测试通过**，覆盖：

- `PieceFactory`：同 seed 序列一致、7-Bag 完整性、形状隔离、出生位置；
- `Board`/`GameEngine`：碰撞、锁定、消行、移动、计分、等级、行数、十六进制分数、游戏结束、旋转；
- 高分 XML：往返、缺失、损坏、被占用、只写更高分、保存失败降级；
- 回放：JSON 往返、损坏/缺失文件降级、录制帧号与种子、暂停不推进帧、倍速间隔；
- 整局确定性回放：录制 → 保存/读取 → 播放 → 状态与分数一致。

`BoardTests` 目前用一个较大的集成测试覆盖核心棋盘流程，后续可按碰撞、消行、移动、计分、旋转拆成更细的测试，并清理文件底部的同名占位 `Board` 类。

## 已知限制与后续改进

- 旋转使用简化踢墙，不是完整 SRS；12×16 也不是标准比赛场宽。
- `BoardTests` 的测试粒度较粗，且保留了占位类，后续可拆分清理。
- UI 以手工验收为主，尚未加入窗口缩放、长按和回放 UI 的自动化测试。
- 未实现网络对战；如需扩展，需要额外处理断线、重连和状态同步。
- 可选改进：主题切换、更多计分规则/方块配置。

## 开发约定

- `main` 分支合并前至少保证 Core 与测试可构建；发布前要求整个解决方案可构建。
- 功能开发走 `feature/*` 分支，通过 Pull Request 合并。
- 提交信息使用 `feat:` / `fix:` / `test:` / `refactor:` / `chore:` 前缀。
- 编译产物（`bin/`、`obj/`、`.vs/`、`publish/`）不进入版本库。

## AI 使用声明

详见研究报告附录《AI 使用声明》。
