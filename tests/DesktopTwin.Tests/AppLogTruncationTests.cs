using System.IO;
using System.Text;
using DesktopTwin.Services;

namespace DesktopTwin.Tests;

public sealed class AppLogTruncationTests
{
    [Fact]
    public void AsciiWithinBudgetIsUnchanged()
    {
        var text = new string('a', 1024);

        Assert.Equal(text, AppLog.TruncateToUtf8Bytes(text, 1024));
    }

    [Fact]
    public void TruncatesByUtf8BytesNotUtf16Chars()
    {
        var text = "prefix:" + new string('中', 6000);

        var result = AppLog.TruncateToUtf8Bytes(text, 1024);

        Assert.True(Encoding.UTF8.GetByteCount(result) <= 1024);
        Assert.StartsWith("prefix:中", result);
        Assert.DoesNotContain('\uFFFD', result);
        Assert.True(result.Length < text.Length);
    }

    [Fact]
    public void DoesNotSplitSurrogatePair()
    {
        var text = "abc" + "😀" + "😀";

        var result = AppLog.TruncateToUtf8Bytes(text, 7);

        Assert.Equal("abc😀", result);
    }

    [Fact]
    public void ZeroBudgetReturnsEmpty()
    {
        Assert.Equal(string.Empty, AppLog.TruncateToUtf8Bytes("abc", 0));
    }

    [Fact]
    public void RotationFailureDoesNotDeleteCurrentLog()
    {
        var directory = Path.Combine(Path.GetTempPath(), "desktop-twin-tests-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var current = Path.Combine(directory, "current.log");
        var archive = Path.Combine(directory, "previous.log");
        File.WriteAllText(current, "current");
        File.WriteAllText(archive, "archive");
        try
        {
            using (var locked = new FileStream(archive, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.False(AppLog.TryRotateLog(current, archive));
                Assert.True(File.Exists(current));
            }

            Assert.True(AppLog.TryRotateLog(current, archive));
            Assert.False(File.Exists(current));
            Assert.Equal("current", File.ReadAllText(archive));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
