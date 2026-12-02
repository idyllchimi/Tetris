# Tetris（C# 大作业 · .NET 10 · WinForms）

一个基于 C# 与 .NET 10 (LTS) 的俄罗斯方块游戏。游戏逻辑与界面渲染分离，核心逻辑由 xUnit 单元测试覆盖；规划支持高分 XML 持久化，并已实现基于“随机种子 + 操作序列”的录制与回放 Core。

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
│   ├── gameengine.cs     # 游戏循环、计分、种子与帧号
│   └── replay.cs         # 回放：录制、JSON 存取、ReplayPlayer
├── Tetris.Core.Tests/    # xUnit 单元测试，仅引用 Core
│   ├── BoardTests.cs
│   ├── PieceFactoryTests.cs
│   └── ReplayTests.cs
└── Tetris.UI/            # WinForms 界面：只做渲染与输入转发
```

## 构建与运行

当前 Core 与测试可独立构建：

```bash
dotnet build Tetris.Core/Tetris.Core.csproj
dotnet test Tetris.Core.Tests/Tetris.Core.Tests.csproj
```

UI 接入完成后运行：

```bash
dotnet run --project Tetris.UI
```

> 目前 `dotnet build Tetris.slnx` 仍会失败在 UI（`MainForm.cs` 的 namespace 与 `Timer` 歧义），详见“当前进度与交接”。

## 操作说明

| 按键 | 功能 |
|---|---|

> 当前 UI 尚未接入绘制与输入，上表待 UI 完成后填写。回放计划：空格暂停/继续，`1/2/4` 切换倍速。

## 游戏规则

- 游戏区域：**12 列 × 16 行**。
- 计分：一次消除 `k` 行得 **`100 × k`** 分（单行 100，双行 200，三行 300，四行 400）。
- 等级：随已消行数提升而加速下落。
- 界面显示：分数（**十六进制**）、等级、已消行数、下一个方块。
- 游戏结束：新方块无法在出生位置放置时判定结束。

## 高分持久化

> 当前状态：高分 XML 尚未实现；以下为需求约定，存档路径与实现由负责同学补充。

- 历史最高分以 **XML** 格式保存在本地，程序启动时自动读取。
- 存档路径：
- 异常降级行为：
  - 存档**不存在**：视为 0 分，正常启动；
  - 存档**损坏**：捕获解析异常，回退为 0 分，不闪退；
  - 文件**被占用**或**目录只读**：本次保存失败但不中断游戏，界面给出提示。

## 单元测试

`Tetris.Core.Tests` 使用 xUnit。当前已通过 10 个测试，主要覆盖：

- `PieceFactory`：同 seed 序列一致、7-Bag 完整性、形状隔离、出生位置；
- 回放：JSON 往返、损坏/缺失文件降级、录制帧号与种子、暂停不推进帧、倍速间隔。

`BoardTests` 目前只有占位测试；碰撞、旋转、消行、计分测试待 `Board` 实现后补充。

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

### 待补测试

`Board.CheckCollision`、`LockPiece`、`ClearFullLines` 实现后，补一条“整局确定性回放”测试：

- 脚本化输入并录制一局；
- 保存/读取回放；
- 用 `ReplayPlayer` 播完；
- 比较 `Score`、`FinalFrame`、棋盘哈希与下一个方块类型，确认与原局一致。

这正是当前 `ReplayTests` 末尾 TODO 的内容。

## 当前进度与交接

- **Core**：`PieceFactory` 与回放 Core 已完成，`Tetris.Core` 构建通过，10 个测试通过。
- **UI**：尚未接入回放与绘制；`dotnet build Tetris.slnx` 仍失败：
  - `MainForm.cs:4` 的 `using Tetris.Core;` 需要删除（Core 目前是全局 namespace），或等 Core 统一加 namespace 后再保留；
  - `MainForm.cs:11-12` 的 `Timer` 需要写成 `System.Windows.Forms.Timer` 以消除歧义。
- **Board**：`CheckCollision`、`LockPiece`、`ClearFullLines` 仍是空实现，游戏本身与“整局回放确定性”测试都依赖它。
- **交接顺序**：Board/Engine → UI 渲染与输入 → 回放 UI（保存/读取/暂停/倍速）→ 确定性回放测试 → 高分 XML。

## 开发约定

- `main` 分支合并前至少保证 Core 与测试可构建；UI 接入后要求整个解决方案可构建。
- 功能开发走 `feature/*` 分支，通过 Pull Request 合并。
- 提交信息使用 `feat:` / `fix:` / `test:` / `refactor:` / `chore:` 前缀。
- 编译产物（`bin/`、`obj/`、`.vs/`）不进入版本库。

## AI 使用声明

详见研究报告附录《AI 使用声明》。

