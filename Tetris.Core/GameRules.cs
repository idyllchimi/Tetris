// 等级/下落速度规则集中在这里，避免引擎和 UI 各写一份。
public static class GameRules
{
    // 每消 10 行升 1 级
    public const int LinesPerLevel = 10;

    // 1 级每 500ms 下落一格，每升 1 级加快 40ms，最快 100ms
    public const int BaseFallIntervalMs = 500;
    public const int FallIntervalStepMs = 40;
    public const int MinFallIntervalMs = 100;

    public static int LevelForLines(int lines)
    {
        return 1 + Math.Max(0, lines) / LinesPerLevel;
    }

    public static int FallIntervalMsForLevel(int level)
    {
        int safeLevel = Math.Max(1, level);
        return Math.Max(MinFallIntervalMs,
            BaseFallIntervalMs - (safeLevel - 1) * FallIntervalStepMs);
    }
}
