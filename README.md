# Tetris（C# 大作业 · .NET 10 · WinForms）

一个基于 C# 与 .NET 10 (LTS) 的俄罗斯方块游戏。游戏逻辑与界面渲染分离，核心逻辑由 xUnit 单元测试覆盖；支持高分 XML 持久化与异常降级，并已实现基于“随机种子 + 操作序列”的录制与回放 Core。

## 环境要求

- Windows 11
- [Visual Studio 2026](https://visualstudio.microsoft.com/)（工作负载：**.NET 桌面开发**）
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)（LTS）
- 可选：[Git for Windows](https://git-scm.com/download/win)（若需在命令行使用 Git）

## 项目结构

```
Tetris.slnx
├── Tetris.Core/          # 类库：游戏逻辑，零 UI 依赖
│   ├── Board.cs          # 12×16 棋盘、碰撞检测、消行
│   ├── Piece.cs          # 七种方块、旋转与 PieceFactory（7-Bag）
│   ├── gameengine.cs     # 游戏循环、计分、等级、行数、种子与帧号
│   ├── GameRules.cs      # 等级与下落速度规则
│   ├── HighScoreStore.cs # 高分 XML 读写与异常降级
│   └── replay.cs         # 回放：录制、JSON 存取、ReplayPlayer
├── Tetris.Core.Tests/    # xUnit 单元测试，仅引用 Core
│   ├── BoardTests.cs
│   ├── PieceFactoryTests.cs
│   ├── GameRulesTests.cs
│   ├── HighScoreStoreTests.cs
│   └── ReplayTests.cs
└── Tetris.UI/            # WinForms 界面：统计栏 + 待接入的棋盘绘制/输入
```

## 构建与运行

当前构建与测试：

```bash
dotnet build Tetris.slnx
dotnet test Tetris.Core.Tests/Tetris.Core.Tests.csproj
```

启动 WinForms 应用：

```bash
dotnet run --project Tetris.UI/Tetris.UI.csproj
```

> UI 目前有统计栏（十六进制分数、等级、行数、最高分），但还没有棋盘绘制和键盘输入，还不能算完整可玩游戏。

## 操作说明

| 按键 | 功能 |
|---|---|

> 当前 UI 尚未接入绘制与输入，上表待 UI 完成后填写。回放计划：空格暂停/继续，`1/2/4` 切换倍速。

## 游戏规则

- 游戏区域：**12 列 × 16 行**。
- 计分：一次消除 `k` 行得 **`100 × k`** 分（单行 100，双行 200，三行 300，四行 400）。
- 等级：每累计消除 **10 行**升 1 级。
- 下落速度：1 级每 **500ms** 下落一格，每升 1 级加快 **40ms**，最快 **100ms**。
- 界面显示：分数（**十六进制**，如 `0xC8`）、等级、已消行数、最高分；下一个方块面板待 UI 接入。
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

## 单元测试

`Tetris.Core.Tests` 使用 xUnit。当前已通过 20 个测试，主要覆盖：

- `PieceFactory`：同 seed 序列一致、7-Bag 完整性、形状隔离、出生位置；
- `Board`/`GameEngine`：碰撞、锁定、消行、移动、计分、等级、行数、十六进制分数、游戏结束、旋转；
- 高分 XML：往返、缺失、损坏、被占用、只写更高分、保存失败降级；
- 回放：JSON 往返、损坏/缺失文件降级、录制帧号与种子、暂停不推进帧、倍速间隔；
- 整局确定性回放：录制 → 保存/读取 → 播放 → 状态与分数一致。

`BoardTests` 目前用一个较大的集成测试覆盖碰撞、锁定、消行、移动、计分、游戏结束和旋转；建议后续拆成更细的独立测试，并清理文件底部的同名占位 `Board` 类。

运行：

```bash
dotnet test Tetris.Core.Tests/Tetris.Core.Tests.csproj
```

## 扩展功能：录制与回放

**状态：Core 已完成，UI 待接入。** 采用“随机种子 + 操作序列”的事件回放，不保存每帧棋盘快照。

- 录制：`ReplayRecorder` 在每次玩家操作后记录 `(FrameNumber, PlayerAction)`；`Seed` 来自 `GameEngine`。
- 保存：`GameReplay.TrySaveToFile(path, out error)`，JSON 格式，先写临时文件再替换。
- 读取：`GameReplay.TryLoadFromFile(path, out error)`，会检查版本、文件大小、操作数、帧号与未知操作。
- 回放：`ReplayPlayer` 用同一个 seed 重建 `GameEngine`，按帧号应用操作并推进 `Tick()`；支持 `IsPaused` 与 `Speed`。
- 时间轴：**一次下落 Tick 记一帧**；`GameEngine.Tick()` 内部自增 `CurrentFrame`，UI 不要手动修改。
- 失败处理：`Try*` 方法返回 `false`/`null` 并给出 `error`，UI 只负责显示，不抛异常。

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

### UI 接入约定

1. 正常游戏：`_gameTimer.Interval` 由当前等级决定，每次 tick 只调用 `_engine.Tick()`；**不要**再手动 `CurrentFrame++`。
2. 输入：先调用 `_engine.MoveLeft()` 等，再调用 `_recorder.Record(PlayerAction.MoveLeft)`。
3. 游戏结束：`_recorder.TrySaveToFile(path, out var error)`；失败只提示，不中断。
4. 回放：`GameReplay.TryLoadFromFile(...)` → `new ReplayPlayer(replay)` → `_replayTimer.Interval = player.TickIntervalMs` → 每次 tick 调 `player.Advance()`；回放 Timer **不要**再单独调用 `engine.Tick()`。
5. 暂停：停止回放 Timer 或 `player.IsPaused = true`；倍速：改 `player.Speed` 后同步 `_replayTimer.Interval = player.TickIntervalMs`。
6. 回放不更新高分记录。

### 确定性回放测试

`ReplayTests.RecordedGame_ReplaysToSameFinalState` 已经覆盖：

- 固定 seed + 脚本输入录制一局；
- 保存/读取回放；
- 用 `ReplayPlayer` 播放；
- 比较 `Score`、`ScoreHex`、`Lines`、`Level`、`CurrentFrame`、棋盘、当前/预告方块状态，确认与原局一致。

## 当前进度与交接

- **Core**：`Board`、`GameEngine`、`PieceFactory`、等级/行数、十六进制分数、高分 XML、回放 Core 已完成；`Tetris.Core` 构建通过，20 个测试通过。
- **UI**：已修复编译错误，并加了统计栏；启动时读取高分 XML，游戏结束时只在更高分时保存，状态栏显示十六进制分数、等级、行数和最高分。但还没有棋盘绘制、键盘输入、暂停、回放 UI。
- **BoardTests**：测试已覆盖主要核心逻辑，但仍是一个大测试方法，且保留了同名占位 `Board` 类，建议后续拆分和清理。
- **下一步**：UI 棋盘绘制与输入 → 回放 UI（保存/读取/暂停/倍速）→ 测试拆分。

## 开发约定

- `main` 分支合并前至少保证 Core 与测试可构建；UI 接入后要求整个解决方案可构建。
- 功能开发走 `feature/*` 分支，通过 Pull Request 合并。
- 提交信息使用 `feat:` / `fix:` / `test:` / `refactor:` / `chore:` 前缀。
- 编译产物（`bin/`、`obj/`、`.vs/`）不进入版本库。

## AI 使用声明

详见研究报告附录《AI 使用声明》。

