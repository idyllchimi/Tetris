namespace Tetris.Core.Tests
{
    public class HighScoreStoreTests
    {
        [Fact]
        public void SaveAndLoad_RoundTripsXml()
        {
            string directory = CreateTempDirectory();
            string path = Path.Combine(directory, "highscore.xml");

            try
            {
                var store = new HighScoreStore(path);
                var data = new HighScoreData
                {
                    Score = 0xABC,
                    Lines = 23,
                    Level = 3,
                    AchievedAt = new DateTime(2026, 12, 3, 15, 0, 0)
                };

                Assert.True(store.TrySave(data, out var saveError), saveError);

                HighScoreLoadResult result = store.Load();

                Assert.False(result.HasError);
                Assert.True(result.LoadedFromFile);
                Assert.Equal(0xABC, result.Data.Score);
                Assert.Equal(23, result.Data.Lines);
                Assert.Equal(3, result.Data.Level);
                Assert.Contains("<HighScore", File.ReadAllText(path));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void MissingFile_ReturnsZeroWithoutError()
        {
            string directory = CreateTempDirectory();
            string path = Path.Combine(directory, "missing.xml");

            try
            {
                var result = new HighScoreStore(path).Load();

                Assert.False(result.LoadedFromFile);
                Assert.False(result.HasError);
                Assert.Equal(0, result.Data.Score);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void CorruptFile_ReturnsZeroWithError()
        {
            string directory = CreateTempDirectory();
            string path = Path.Combine(directory, "highscore.xml");

            try
            {
                File.WriteAllText(path, "<HighScore><Score>not-an-int</Score></HighScore>");

                var result = new HighScoreStore(path).Load();

                Assert.True(result.HasError);
                Assert.Equal(0, result.Data.Score);
                Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void UpdateIfHigher_OnlyOverwritesWithStrictlyHigherScore()
        {
            string directory = CreateTempDirectory();
            string path = Path.Combine(directory, "highscore.xml");

            try
            {
                var store = new HighScoreStore(path);

                Assert.True(store.TryUpdateIfHigher(100, 4, 1, out bool updated, out var error), error);
                Assert.True(updated);

                Assert.True(store.TryUpdateIfHigher(50, 2, 1, out updated, out error), error);
                Assert.False(updated);
                Assert.Equal(100, store.Load().Data.Score);

                Assert.True(store.TryUpdateIfHigher(100, 9, 2, out updated, out error), error);
                Assert.False(updated);
                Assert.Equal(100, store.Load().Data.Score);

                Assert.True(store.TryUpdateIfHigher(150, 10, 2, out updated, out error), error);
                Assert.True(updated);
                Assert.Equal(150, store.Load().Data.Score);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void SaveFailure_ReturnsErrorWithoutThrowing()
        {
            string directory = CreateTempDirectory();
            string parentPath = Path.Combine(directory, "not-a-directory");

            try
            {
                // 让目标路径的“父目录”其实是一个文件，保存应当优雅失败。
                File.WriteAllText(parentPath, "x");
                var store = new HighScoreStore(Path.Combine(parentPath, "highscore.xml"));

                bool saved = store.TrySave(new HighScoreData { Score = 1 }, out var error);

                Assert.False(saved);
                Assert.False(string.IsNullOrWhiteSpace(error));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void LockedFile_ReturnsErrorWithoutThrowing()
        {
            if (!OperatingSystem.IsWindows())
                return;

            string directory = CreateTempDirectory();
            string path = Path.Combine(directory, "highscore.xml");

            try
            {
                var store = new HighScoreStore(path);
                Assert.True(store.TrySave(new HighScoreData { Score = 1 }, out _));

                using (var lockStream = new FileStream(
                           path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    HighScoreLoadResult result = store.Load();

                    Assert.True(result.HasError);
                    Assert.Equal(0, result.Data.Score);
                }
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), $"tetris-highscore-{Guid.NewGuid():N}");
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
