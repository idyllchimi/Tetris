/*
 * 回放契约（时间轴 B：一次下落 Tick 记一帧）
 * ------------------------------------------------------------------
 * 录制端（正常游戏）：
 *   1. UI 每次 Timer 只调用 engine.Tick()，不要手动修改 CurrentFrame；
 *   2. 玩家操作后调用 engine.MoveLeft()/...，再调用 recorder.Record(action)；
 *   3. 游戏结束时调用 recorder.TrySaveToFile(path, out error)。
 *
 * 回放端：
 *   1. GameReplay.TryLoadFromFile(path, out error) 读取；
 *   2. new ReplayPlayer(replay)，Timer.Interval = player.TickIntervalMs；
 *   3. Timer 里只调用 player.Advance()，不要再调用 engine.Tick()；
 *   4. 暂停停止 Timer 或 player.IsPaused = true；
 *      倍速修改 player.Speed 后，重新设置 Timer.Interval = player.TickIntervalMs。
 *
 * 失败处理：Try* 方法返回 false/null + error，UI 只负责显示，不抛异常。
 *
 * 待办：Board 的 CheckCollision/LockPiece/ClearFullLines 完成后，
 *       在 ReplayTests 中补“整局回放分数一致”的确定性测试。
 */
using System.Text.Json;
using System.Text.Json.Serialization;

// 玩家操作：时间由帧号表示，不再单独记录 tick
public enum PlayerAction { MoveLeft, MoveRight, Rotate, SoftDrop, HardDrop, ClearBoard }

// 定义一个记录条目
public struct ReplayFrame
{
    public int FrameNumber { get; set; } // 当前是游戏的第几帧（一次下落 Tick 记一帧）
    public PlayerAction Action { get; set; } // 玩家做了什么操作
}

// 回放数据：种子 + 操作序列 + 最小元数据
public class GameReplay
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public int Version { get; set; } = CurrentVersion;
    public int Seed { get; set; }
    public int TickIntervalMs { get; set; } = 500;
    public DateTime RecordedAt { get; set; } = DateTime.Now;
    public List<ReplayFrame> Actions { get; set; } = new();
    public int FinalScore { get; set; }
    public int FinalFrame { get; set; }

    // 保存到文件：先写临时文件再替换，避免写一半留下损坏存档
    public bool TrySaveToFile(string path, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(path))
        {
            error = "回放文件路径为空。";
            return false;
        }

        string? tempPath = null;
        try
        {
            string fullPath = Path.GetFullPath(path);
            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            string json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, fullPath, overwrite: true);
            tempPath = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or ArgumentException
                                   or NotSupportedException
                                   or JsonException)
        {
            error = $"保存回放失败：{ex.Message}";
            return false;
        }
        finally
        {
            if (tempPath is not null)
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch
                {
                    // 临时文件清理失败不影响调用方
                }
            }
        }
    }

    // 从文件读取：所有可预期异常都转成错误信息，不向 UI 抛出
    public static GameReplay? TryLoadFromFile(string path, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(path))
        {
            error = "回放文件路径为空。";
            return null;
        }

        try
        {
            if (!File.Exists(path))
            {
                error = "回放文件不存在。";
                return null;
            }

            if (new FileInfo(path).Length > 5 * 1024 * 1024)
            {
                error = "回放文件过大。";
                return null;
            }

            string json;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                json = reader.ReadToEnd();
            }

            GameReplay? replay = JsonSerializer.Deserialize<GameReplay>(json, JsonOptions);
            if (replay is null)
            {
                error = "回放文件内容为空。";
                return null;
            }

            if (replay.Version > CurrentVersion)
            {
                error = $"回放文件版本过新（{replay.Version}）。";
                return null;
            }

            List<ReplayFrame>? actions = replay.Actions;
            if (actions is null)
            {
                error = "回放文件缺少操作序列。";
                return null;
            }

            if (actions.Count > 200_000)
            {
                error = "回放文件包含的操作过多。";
                return null;
            }

            foreach (var frame in actions)
            {
                if (frame.FrameNumber < 0)
                {
                    error = "回放文件包含非法帧号。";
                    return null;
                }

                if (!Enum.IsDefined(typeof(PlayerAction), frame.Action))
                {
                    error = "回放文件包含未知操作。";
                    return null;
                }
            }

            if (replay.TickIntervalMs <= 0)
                replay.TickIntervalMs = 500;

            // 稳定排序：同一帧内的操作保持原来的先后顺序
            replay.Actions = actions.OrderBy(f => f.FrameNumber).ToList();
            return replay;
        }
        catch (JsonException)
        {
            error = "回放文件格式损坏。";
            return null;
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or ArgumentException
                                   or NotSupportedException)
        {
            error = $"读取回放失败：{ex.Message}";
            return null;
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

// 录制：把引擎当前帧和玩家操作记下来
public class ReplayRecorder
{
    private readonly GameEngine _engine;
    private readonly GameReplay _currentReplay;

    public ReplayRecorder(GameEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _currentReplay = new GameReplay
        {
            Seed = engine.Seed,
            RecordedAt = DateTime.Now
        };
    }

    public GameReplay CurrentReplay => _currentReplay;

    // 每次玩家操作后调用一次；帧号取引擎当前帧。
    // 不在这里按 IsGameOver 过滤：如果 HardDrop 正好导致游戏结束，
    // 这次操作也必须记下来，否则回放会缺最后一步。
    public void Record(PlayerAction action)
    {
        _currentReplay.Actions.Add(new ReplayFrame
        {
            FrameNumber = _engine.CurrentFrame,
            Action = action
        });
    }

    // 游戏结束时保存；返回失败原因给 UI 显示，不抛异常
    public bool TrySaveToFile(string path, out string? error)
    {
        _currentReplay.FinalScore = _engine.Score;
        _currentReplay.FinalFrame = _engine.CurrentFrame;
        return _currentReplay.TrySaveToFile(path, out error);
    }
}

// 回放播放器：不依赖 UI，由 UI 的 Timer 驱动 Advance()
public sealed class ReplayPlayer
{
    private readonly GameReplay _replay;
    private int _nextActionIndex;

    public GameEngine Engine { get; }
    public bool IsPaused { get; set; }
    public double Speed { get; set; } = 1.0;

    public int CurrentFrame => Engine.CurrentFrame;
    public bool IsFinished => Engine.IsGameOver;

    // UI 可直接把这个值赋给 Timer.Interval；倍速只影响播放节奏，不影响逻辑
    public int TickIntervalMs
    {
        get
        {
            double speed = double.IsNaN(Speed) || Speed <= 0 ? 1.0 : Speed;
            return Math.Max(16, (int)(_replay.TickIntervalMs / speed));
        }
    }

    public ReplayPlayer(GameReplay replay)
    {
        _replay = replay ?? throw new ArgumentNullException(nameof(replay));
        Engine = new GameEngine(replay.Seed);
        Engine.StartGame();
    }

    // 应用当前帧应执行的操作，然后推进一个逻辑帧
    public void Advance()
    {
        if (IsPaused || Engine.IsGameOver) return;

        while (_nextActionIndex < _replay.Actions.Count &&
               _replay.Actions[_nextActionIndex].FrameNumber <= Engine.CurrentFrame)
        {
            Apply(_replay.Actions[_nextActionIndex].Action);
            _nextActionIndex++;

            if (Engine.IsGameOver) return;
        }

        Engine.Tick();
    }

    private void Apply(PlayerAction action)
    {
        switch (action)
        {
            case PlayerAction.MoveLeft:
                Engine.MoveLeft();
                break;
            case PlayerAction.MoveRight:
                Engine.MoveRight();
                break;
            case PlayerAction.Rotate:
                Engine.RotatePiece();
                break;
            case PlayerAction.SoftDrop:
                Engine.SoftDrop();
                break;
            case PlayerAction.HardDrop:
                Engine.HardDrop();
                break;
            case PlayerAction.ClearBoard:
                Engine.ClearBoard();
                break;
        }
    }
}
