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
└── Tetris.UI/            # WinForms 界面：棋盘绘制、键盘输入、暂停、统计栏、回放 UI
    ├── MainForm.cs        # 窗体编排：输入→引擎、定时器、暂停、高分、回放（保存/读取/倍速）
    ├── MainForm.Designer.cs
    ├── BoardRenderer.cs   # 纯绘制：棋盘格子、当前块、幽灵块、暂停/结束覆盖层
    ├── BoardPanel.cs      # 棋盘控件（只画快照）
    ├── NextPiecePanel.cs  # 「下一个方块」面板
    ├── StatsPanel.cs      # 分数/等级/消行/最高分/帧号/状态
    ├── GameSnapshot.cs    # 游戏状态快照，可脱离界面创建与复制
    └── Theme.cs           # 配色与圆角绘制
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

> UI 已完成：12×16 棋盘绘制（含当前方块、幽灵落点、已锁定方块）、键盘输入与长按连发、暂停、统计栏、下一个方块面板，以及回放的保存/读取/暂停/倍速。

## 操作说明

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
| `Esc`（仅回放） | 退出回放，回到自由练习状态 |

> 暂停不推进帧号；回放模式下键盘输入被忽略，只响应暂停、倍速、退出和换文件。

## 游戏规则

- 游戏区域：**12 列 × 16 行**。
- 计分：一次消除 `k` 行得 **`100 × k`** 分（单行 100，双行 200，三行 300，四行 400）。
- 等级：每累计消除 **10 行**升 1 级。
- 下落速度：1 级每 **500ms** 下落一格，每升 1 级加快 **40ms**，最快 **100ms**。
- 界面显示：分数（**十六进制**，如 `0xC8`）、等级、已消行数、最高分、帧号、当前状态，以及「下一个方块」预览。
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

**状态：Core 与 UI 均已完成。** 采用“随机种子 + 操作序列”的事件回放，不保存每帧棋盘快照。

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

### UI 侧实现要点

- **状态快照**：`GameSnapshot.Capture(engine)` 把棋盘、当前块、预告块、分数、帧号整体复制出来，面板只画快照，不接触引擎；`Clone()` 可再复制一份，暂停和「回放结束」后的冻结画面都靠它。这样游戏状态可以脱离界面创建和复制。
- **结束判定**：录像最后一帧的操作发生在 `finalFrame` 上，而 `ReplayPlayer.Advance()` 是「先应用本帧操作再 Tick」。UI 在 `finalFrame` 这一帧如果还有待应用操作，会多走一帧再把回放停下来，否则最后一手会丢。
- **录制过滤**：无效操作（撞墙、旋转失败）不写入录像，硬降必写，保证回放结果与原局一致且文件更小。
- **保存位置**：游戏结束时自动保存到 `%LOCALAPPDATA%\Tetris\replays\replay-<时间>-seed<种子>.json`；`S` 可另存到任意位置。保存失败只在状态栏提示，不打断游戏。

### 确定性回放测试

`ReplayTests.RecordedGame_ReplaysToSameFinalState` 已经覆盖：

- 固定 seed + 脚本输入录制一局；
- 保存/读取回放；
- 用 `ReplayPlayer` 播放；
- 比较 `Score`、`ScoreHex`、`Lines`、`Level`、`CurrentFrame`、棋盘、当前/预告方块状态，确认与原局一致。

## 当前进度与交接

- **Core**：`Board`、`GameEngine`、`PieceFactory`、等级/行数、十六进制分数、高分 XML、回放 Core 已完成；`Tetris.Core` 构建通过，20 个测试通过。
- **UI**：已完成棋盘绘制（含幽灵落点）、键盘输入与长按连发、暂停、统计栏、下一个方块面板、游戏结束覆盖层，以及回放 UI（打开/保存/暂停/倍速/退出）。高分仍只在正常游戏结束时、且严格更高才写入。
- **BoardTests**：测试已覆盖主要核心逻辑，但仍是一个大测试方法，且保留了同名占位 `Board` 类，建议后续拆分和清理。
- **下一步**：拆分 `BoardTests` → 补 UI 层（`GameSnapshot`/回放接线）测试 → 可选 SRS 踢墙与音效。

## 开发约定

- `main` 分支合并前至少保证 Core 与测试可构建；UI 接入后要求整个解决方案可构建。
- 功能开发走 `feature/*` 分支，通过 Pull Request 合并。
- 提交信息使用 `feat:` / `fix:` / `test:` / `refactor:` / `chore:` 前缀。
- 编译产物（`bin/`、`obj/`、`.vs/`）不进入版本库。

## AI 使用声明

详见研究报告附录《AI 使用声明》。

