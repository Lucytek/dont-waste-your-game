using System;
using DontWasteYourGame.Updates;

namespace DontWasteYourGame.Tests;

public sealed class UpdateTests
{
    [Theory]
    [InlineData("v0.2.2", "0.2.2")]
    [InlineData("v0.10.0", "0.10.0")]
    [InlineData("v1.0", "1.0.0")]
    [InlineData("v0.2.1", null)]
    [InlineData("v0.2.0", null)]
    [InlineData("prova", null)]
    public void Only_a_newer_version_is_announced(string tag, string? expected)
    {
        var found = UpdateCheck.ParseNewVersion($"{{\"tag_name\":\"{tag}\"}}", new Version(0, 2, 1));

        Assert.Equal(expected, found?.ToString());
    }

    [Fact]
    public void Answer_without_a_version_is_ignored() =>
        Assert.Null(UpdateCheck.ParseNewVersion("{\"message\":\"Not Found\"}", new Version(0, 2, 1)));
}
