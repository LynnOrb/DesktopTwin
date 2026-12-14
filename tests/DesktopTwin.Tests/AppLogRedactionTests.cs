using DesktopTwin.Services;

namespace DesktopTwin.Tests;

public sealed class AppLogRedactionTests
{
    [Theory]
    [InlineData("Bearer abc.def.ghi", "Bearer [redacted]")]
    [InlineData("Authorization: Bearer abc.def", "Authorization: [redacted]")]
    [InlineData("Authorization: Basic dXNlcjpwYXNz", "Authorization: [redacted]")]
    [InlineData("Authorization: Digest username=\"u\", response=\"r\"", "Authorization: [redacted]")]
    [InlineData("password=hunter2", "password=[redacted]")]
    [InlineData("passwd: hunter2", "passwd: [redacted]")]
    [InlineData("pwd = abc", "pwd = [redacted]")]
    [InlineData("secret: 's3cr3t'", "secret: [redacted]")]
    [InlineData("token: \"abc def\"", "token: [redacted]")]
    [InlineData("""{"password":"abc\"TAIL"}""", """{"password":[redacted]}""")]
    [InlineData("""secret: 'a\'TAIL'""", "secret: [redacted]")]
    [InlineData("api-key = xyz", "api-key = [redacted]")]
    [InlineData("https://x?token=abc&foo=bar", "https://x?token=[redacted]&foo=bar")]
    [InlineData("token=abc; password=def", "token=[redacted]; password=[redacted]")]
    [InlineData("password=a\r\ntoken=b", "password=[redacted]\r\ntoken=[redacted]")]
    public void RedactsCommonCredentialShapes(string input, string expected)
    {
        Assert.Equal(expected, AppLog.Redact(input));
    }

    [Theory]
    [InlineData("normal message")]
    [InlineData("secret sauce")]
    [InlineData("token")]
    [InlineData("Authorization")]
    public void LeavesTextWithoutAValueUnchanged(string input)
    {
        Assert.Equal(input, AppLog.Redact(input));
    }

    [Fact]
    public void RedactsKeyValueEvenWhenTheValueIsAnOrdinaryWord()
    {
        // 宁可误伤普通文本，也不能把真正的凭据漏进日志。
        Assert.Equal("token: [redacted]", AppLog.Redact("token: refresh"));
    }
}
