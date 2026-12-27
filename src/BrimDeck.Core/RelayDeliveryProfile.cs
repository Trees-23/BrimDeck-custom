using System.Text.Json;
using System.Text.Json.Serialization;

namespace BrimDeck.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RelayDeliveryProfile(int Version, string Application, string ProfileId, string DataDirectory, string CcSwitchDataDirectory, string UpdateMode)
{
    public static RelayDeliveryProfile? Read(string applicationFolder)
    {
        string path = Path.Combine(applicationFolder, "relay-profile.json"), text;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > 16_384) throw new InvalidDataException("二开启动配置过大");
            using var reader = new StreamReader(stream); text = reader.ReadToEnd();
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        var profile = JsonSerializer.Deserialize<RelayDeliveryProfile>(text, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            ?? throw new InvalidDataException("二开启动配置无效");
        if (profile.Version != 1 || profile.Application != "brimdeck" || profile.UpdateMode != "manual" ||
            string.IsNullOrEmpty(profile.ProfileId) || profile.ProfileId.Length > 32 || profile.ProfileId.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-') ||
            !Owned(profile.DataDirectory, "brimdeck") || !Owned(profile.CcSwitchDataDirectory, "cc-switch"))
            throw new InvalidDataException("二开启动配置或数据目录标记无效，未回退原版目录");
        return profile;
    }
    private static bool Owned(string? path, string application) => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) &&
        !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Contains("..") &&
        File.ReadAllText(Path.Combine(path, ".relay-data-owned")) == "relay-data-v1:" + application;
}

// Custom copies have no official download/install path, even if an old setting
// enables checks. Personal releases are reviewed and installed manually.
public sealed class ManualRelayUpdates(string version) : IAppUpdateBackend
{
    public string CurrentVersion => version;
    public bool CanInstall => false;
    public AppRelease? PendingRelease => null;
    public Task<AppRelease?> CheckAsync(CancellationToken cancellation) => Task.FromResult<AppRelease?>(null);
    public Task DownloadAsync(AppRelease release, Action<int> progress, CancellationToken cancellation) => Task.FromException(new InvalidOperationException("个人二开版使用手动更新"));
    public void PrepareRestart() => throw new InvalidOperationException("个人二开版使用手动更新");
}
