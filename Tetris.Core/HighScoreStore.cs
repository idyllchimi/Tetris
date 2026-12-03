using System.Xml.Serialization;

// 高分数据：只保留一条历史最高分，XML 序列化用。
[XmlRoot("HighScore")]
public class HighScoreData
{
    public int Version { get; set; } = 1;
    public int Score { get; set; }
    public int Lines { get; set; }
    public int Level { get; set; } = 1;
    public DateTime AchievedAt { get; set; }
}

// 读取结果：成功、文件不存在、损坏都通过这个对象返回，UI 不需要处理异常。
public sealed class HighScoreLoadResult
{
    public HighScoreData Data { get; }
    public string? ErrorMessage { get; }
    public bool LoadedFromFile { get; }
    public bool HasError => ErrorMessage is not null;

    public HighScoreLoadResult(HighScoreData data, string? errorMessage = null, bool loadedFromFile = false)
    {
        Data = data;
        ErrorMessage = errorMessage;
        LoadedFromFile = loadedFromFile;
    }
}

// 高分 XML 的读写与降级处理
public sealed class HighScoreStore
{
    public const int CurrentVersion = 1;
    private const long MaxFileBytes = 1024 * 1024;

    private static readonly XmlSerializer Serializer = new(typeof(HighScoreData));

    public string FilePath { get; }

    public HighScoreStore(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath)
            ? GetDefaultPath()
            : Path.GetFullPath(filePath);
    }

    // 默认放在用户本地应用数据目录，避免写入 Program Files 时被拒绝。
    public static string GetDefaultPath()
    {
        string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(root))
            root = AppContext.BaseDirectory;

        return Path.Combine(root, "Tetris", "highscore.xml");
    }

    // 文件不存在时返回 0 分；损坏、被占用、无权限时返回 0 分 + 错误信息。
    public HighScoreLoadResult Load()
    {
        if (!File.Exists(FilePath))
            return new HighScoreLoadResult(new HighScoreData());

        try
        {
            if (new FileInfo(FilePath).Length > MaxFileBytes)
                return Corrupt("高分存档过大。");

            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var data = Serializer.Deserialize(stream) as HighScoreData;
            if (data is null)
                return Corrupt("高分存档内容为空。");

            if (data.Version > CurrentVersion)
                return Corrupt($"高分存档版本过新（{data.Version}）。");

            if (data.Score < 0 || data.Lines < 0 || data.Level < 1)
                return Corrupt("高分存档包含非法数值。");

            return new HighScoreLoadResult(data, null, true);
        }
        catch (InvalidOperationException)
        {
            return Corrupt("高分存档格式损坏。");
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or NotSupportedException
                                   or ArgumentException)
        {
            return Corrupt($"读取高分存档失败：{ex.Message}");
        }
    }

    // 原子保存：先写临时文件，再替换目标文件。
    public bool TrySave(HighScoreData data, out string? error)
    {
        error = null;
        if (data is null)
        {
            error = "高分数据为空。";
            return false;
        }

        if (data.Score < 0 || data.Lines < 0 || data.Level < 1)
        {
            error = "高分数据包含非法数值。";
            return false;
        }

        string? tempPath = null;
        try
        {
            data.Version = CurrentVersion;
            string fullPath = Path.GetFullPath(FilePath);
            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                Serializer.Serialize(stream, data);
            }

            File.Move(tempPath, fullPath, overwrite: true);
            tempPath = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException
                                   or UnauthorizedAccessException
                                   or InvalidOperationException
                                   or NotSupportedException
                                   or ArgumentException)
        {
            error = $"保存高分失败：{ex.Message}";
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

    // 只有严格更高才写入；低分或平分不会覆盖历史最高分。
    public bool TryUpdateIfHigher(int score, int lines, int level, out bool updated, out string? error)
    {
        updated = false;
        if (score < 0 || lines < 0 || level < 1)
        {
            error = "本次成绩包含非法数值。";
            return false;
        }

        HighScoreLoadResult current = Load();
        if (score <= current.Data.Score)
        {
            error = current.ErrorMessage;
            return true;
        }

        var data = new HighScoreData
        {
            Version = CurrentVersion,
            Score = score,
            Lines = lines,
            Level = level,
            AchievedAt = DateTime.Now
        };

        if (!TrySave(data, out error))
            return false;

        updated = true;
        return true;
    }

    private static HighScoreLoadResult Corrupt(string message)
    {
        return new HighScoreLoadResult(new HighScoreData(), message, true);
    }
}
