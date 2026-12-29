// SPDX-FileCopyrightText: 2025-2026 RdWing
// SPDX-License-Identifier: AGPL-3.0-only

using DvmConsole.Core.Configuration;
using Xunit;

namespace DvmConsole.Storage.Tests;

public sealed class ConfigurationSessionLoaderTests : IDisposable
{
    private const string Codeplug = """
        systems:
          - name: Test
            identity: Console
            address: 127.0.0.1
            port: 62031
            peerId: 1
            rid: "1001"
            aliasPath: ./alias.yml
        zones: []

        """;
    private static readonly string Nested = new string('[', 2_000) + new string(']', 2_000);
    private readonly string root = Directory.CreateTempSubdirectory("neo-session-loader-").FullName;

    [Fact]
    public void DeeplyNestedConfigurationReportsALoadFailure()
    {
        ConsoleSessionLoadResult result = ConfigurationSessionLoader.Load(Write("codeplug.yml", $"systems: {Nested}\n"));

        Assert.Null(result.Topology);
        Assert.StartsWith("Unable to load codeplug:", result.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public void DeeplyNestedAliasFileReportsALoadFailure()
    {
        Write("alias.yml", $"{Nested}\n");

        ConsoleSessionLoadResult result = ConfigurationSessionLoader.Load(Write("codeplug.yml", Codeplug));

        Assert.Null(result.Topology);
        Assert.StartsWith("Unable to load codeplug:", result.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public void DeeplyNestedKeyFileLeavesClearReceiveAvailable()
    {
        Write("keys.yml", $"keys: {Nested}\n");
        ConsoleConfiguration configuration = ConfigurationLoader.Load(
            Write("codeplug.yml", $"{Codeplug}keyFile: ./keys.yml\n"));

        var keys = ConfigurationKeyRingLoader.Load(configuration, out string? warning);
        using var p25 = keys.P25;
        using var dmr = keys.Dmr;
        using var nxdn = keys.Nxdn;

        Assert.StartsWith("Encryption keys unavailable:", warning, StringComparison.Ordinal);
    }

    public void Dispose() => Directory.Delete(root, recursive: true);

    private string Write(string name, string content)
    {
        string path = Path.Combine(root, name);
        File.WriteAllText(path, content);
        return path;
    }
}
