using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DesktopTwin.Services;

/// <summary>
/// 极简文件日志。桌面分身出问题时，用户几乎只能依赖日志定位原因，
/// 因此这里保证：线程安全、单文件按天滚动、写失败不影响主流程。
/// </summary>
public static class AppLog
{
    private const int RetainedDays = 14;
    private const int MaxLogBytes = 4 * 1024 * 1024;
    private const int MaxLogLineBytes = 16 * 1024;
    private static string? _lastLogDay;
    private static readonly Regex Secret = new(
        """
        (?ix)
          (bearer\s+)[\w.+/=_-]+
        | ((?:password|passwd|pwd|secret|token|api[-_]?key)\s*(?:["']\s*)?(?:=|:)\s*)(?:"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|[^\s,;}&]+)
        | (authorization\s*(?:["']\s*)?(?:=|:)\s*)[^\r\n]+
        """,
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly object SyncRoot = new();
    private static string? _logDirectory;

    /// <summary>
    /// 日志目录，默认 <c>%AppData%\DesktopTwin\logs</c>。
    /// </summary>
    public static string LogDirectory => _logDirectory ??= EnsureDirectory();

    /// <summary>
    /// 写入一条信息级日志。
    /// </summary>
    public static void Info(string message)
    {
        Write("INFO ", message, exception: null);
    }

    /// <summary>
    /// 写入一条警告级日志。
    /// </summary>
    public static void Warn(string message, Exception? exception = null)
    {
        Write("WARN ", message, exception);
    }

    /// <summary>
    /// 写入一条错误级日志。
    /// </summary>
    public static void Error(string message, Exception? exception = null)
    {
        Write("ERROR", message, exception);
    }

    private static void Write(string level, string message, Exception? exception)
    {
        var line = new StringBuilder()
            .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture))
            .Append(" [").Append(level).Append("] ")
            .Append(message);

        if (exception is not null)
        {
            line.AppendLine().Append(exception);
        }

        var text = TruncateToUtf8Bytes(Redact(line.ToString()), MaxLogLineBytes);
        System.Diagnostics.Debug.WriteLine(text);

        try
        {
            lock (SyncRoot)
            {
                var directory = LogDirectory;
                var day = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                if (day != _lastLogDay)
                {
                    CleanupOldFiles(directory);
                    _lastLogDay = day;
                }

                var file = Path.Combine(directory, $"desktop-twin-{day}.log");
                if (new FileInfo(file) is { Exists: true, Length: >= MaxLogBytes })
                {
                    // 归档失败不能阻断当前日志追加；继续写入直到下次轮换成功。
                    _ = TryRotateLog(file, Path.ChangeExtension(file, "previous.log"));
                }

                File.AppendAllText(file, text + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch (Exception writeException) when (writeException is IOException
                                                   or UnauthorizedAccessException)
        {
            // 日志写不进去不应影响功能，直接放弃这一条。
        }
    }

    /// <summary>
    /// 对日志文本做最小化脱敏。只覆盖常见的凭据写法，
    /// 不能替代调用方避免把敏感信息拼进日志。
    /// </summary>
    /// <summary>
    /// 把已达上限的日志归档为 previous。归档失败只返回 false，
    /// 调用方仍继续向当前日志追加。
    /// </summary>
    internal static bool TryRotateLog(string file, string archive)
    {
        try
        {
            File.Move(file, archive, overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static string Redact(string text) =>
        Secret.Replace(text, "$1$2$3[redacted]");

    /// <summary>
    /// 按 UTF-8 字节预算截断，保留完整字符，不拆分代理对。
    /// </summary>
    internal static string TruncateToUtf8Bytes(string text, int maxBytes)
    {
        if (maxBytes <= 0)
        {
            return string.Empty;
        }

        if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length);
        var used = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            var size = rune.Utf8SequenceLength;
            if (used + size > maxBytes)
            {
                break;
            }

            builder.Append(rune.ToString());
            used += size;
        }

        return builder.ToString();
    }

    private static string EnsureDirectory()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopTwin",
            "logs");

        try
        {
            Directory.CreateDirectory(directory);
            CleanupOldFiles(directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Path.GetTempPath();
        }

        return directory;
    }

    private static void CleanupOldFiles(string directory)
    {
        var threshold = DateTime.Now.AddDays(-RetainedDays);
        foreach (var file in Directory.EnumerateFiles(directory, "desktop-twin-*.log"))
        {
            try
            {
                if (File.GetLastWriteTime(file) < threshold)
                {
                    File.Delete(file);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // 清理失败可以忽略。
            }
        }
    }
}
