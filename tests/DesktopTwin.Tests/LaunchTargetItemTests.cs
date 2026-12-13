using System;
using System.IO;
using DesktopTwin.Models;
using DesktopTwin.ViewModel;
using Xunit;

namespace DesktopTwin.Tests;

public sealed class LaunchTargetItemTests
{
    [Fact]
    public void 管理员启动时菜单文字带前缀_否则只显示文件名()
    {
        var model = new LaunchTarget
        {
            Path = @"C:\Games\game.exe",
            RunAsAdministrator = false
        };
        var item = new LaunchTargetItem(model, () => { });

        Assert.Equal("game.exe", item.MenuHeader);

        item.RunAsAdministrator = true;
        Assert.Contains("game.exe", item.MenuHeader);
        Assert.NotEqual("game.exe", item.MenuHeader);
    }

    [Fact]
    public void 原位编辑拒绝相对路径和不存在文件()
    {
        var model = new LaunchTarget { Path = @"C:\Games\game.exe" };
        var item = new LaunchTargetItem(model, () => { });

        item.BeginEdit();
        item.EditPath = "relative.exe";
        Assert.False(item.TryValidateEdit(out _, out _));

        item.EditPath = Path.Combine(Path.GetTempPath(), "desktop-twin-missing-" + Guid.NewGuid() + ".exe");
        Assert.False(item.TryValidateEdit(out _, out _));
    }

    [Fact]
    public void 原位编辑保存完整路径和参数并作废旧授权()
    {
        var file = Path.Combine(Path.GetTempPath(), "desktop-twin-target-" + Guid.NewGuid() + ".exe");
        File.WriteAllText(file, string.Empty);
        try
        {
            var model = new LaunchTarget
            {
                Path = @"C:\Games\game.exe",
                ElevatedLaunchConsent = "old-consent"
            };
            var item = new LaunchTargetItem(model, () => { });

            item.BeginEdit();
            item.EditPath = file;
            item.EditArguments = "--windowed";

            Assert.True(item.TryValidateEdit(out var fullPath, out var error), error);
            Assert.True(item.TryCommitEdit(fullPath, out error), error);
            Assert.Equal(Path.GetFullPath(file), item.Path);
            Assert.Equal("--windowed", item.Arguments);
            Assert.Null(model.ElevatedLaunchConsent);
            Assert.False(item.IsEditing);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void 原位编辑保存工作目录并作废旧授权()
    {
        var file = Path.Combine(Path.GetTempPath(), "desktop-twin-target-" + Guid.NewGuid() + ".exe");
        var directory = Path.Combine(Path.GetTempPath(), "desktop-twin-workdir-" + Guid.NewGuid().ToString("N"));
        File.WriteAllText(file, string.Empty);
        Directory.CreateDirectory(directory);
        try
        {
            var model = new LaunchTarget
            {
                Path = @"C:\Games\game.exe",
                ElevatedLaunchConsent = "old-consent"
            };
            var item = new LaunchTargetItem(model, () => { });

            item.BeginEdit();
            item.EditPath = file;
            item.EditArguments = "--windowed";
            item.EditWorkingDirectory = directory;

            Assert.True(item.TryValidateEdit(out var fullPath, out var error), error);
            Assert.True(item.TryCommitEdit(fullPath, out error), error);
            Assert.Equal(Path.GetFullPath(directory), item.WorkingDirectory);
            Assert.Null(model.ElevatedLaunchConsent);
        }
        finally
        {
            File.Delete(file);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void 原位编辑拒绝不存在的工作目录()
    {
        var file = Path.Combine(Path.GetTempPath(), "desktop-twin-target-" + Guid.NewGuid() + ".exe");
        File.WriteAllText(file, string.Empty);
        try
        {
            var model = new LaunchTarget { Path = @"C:\Games\game.exe" };
            var item = new LaunchTargetItem(model, () => { });

            item.BeginEdit();
            item.EditPath = file;
            item.EditWorkingDirectory = Path.Combine(
                Path.GetTempPath(),
                "desktop-twin-missing-" + Guid.NewGuid().ToString("N"));

            Assert.True(item.TryValidateEdit(out var fullPath, out _));
            Assert.False(item.TryCommitEdit(fullPath, out var error));
            Assert.False(string.IsNullOrWhiteSpace(error));
            Assert.Equal(string.Empty, model.WorkingDirectory);
            Assert.True(item.IsEditing);
        }
        finally
        {
            File.Delete(file);
        }
    }
}
