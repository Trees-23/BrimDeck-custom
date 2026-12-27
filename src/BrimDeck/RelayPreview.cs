using System.IO;
using BrimDeck.Core;

namespace BrimDeck;

internal static class RelayPreview
{
    internal static bool Isolated { get; private set; }
    internal static string? Discovery { get; private set; }
    internal static RelayDeliveryProfile? Profile { get; private set; }
    internal static bool Custom => Profile is not null;
    internal static string InstanceSuffix => Isolated ? ".relay." + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(DataHome.Default)))[..16] : Custom ? "." + Profile!.ProfileId : "";
    internal static bool Enabled => Discovery is not null || Environment.GetEnvironmentVariable("BRIMDECK_CC_SWITCH_PREVIEW") == "1";
    internal static void Configure(string[] args)
    {
        if (args is not ["--relay-acceptance", var root, var discovery])
        {
            Profile = RelayDeliveryProfile.Read(AppContext.BaseDirectory);
            if (Profile is not null)
            {
                DataHome.UseDefault(Profile.DataDirectory);
                Discovery = Path.Combine(Profile.CcSwitchDataDirectory, "brimdeck-bridge.json");
                if (args is ["--relay-delivery-acceptance", var acceptance])
                {
                    if (Path.GetFullPath(acceptance) != Path.GetFullPath(Profile.DataDirectory) ||
                        File.ReadAllText(Path.Combine(acceptance, ".brimdeck-relay-acceptance")) != "brimdeck-relay-acceptance-v1")
                        throw new InvalidDataException("二开启动验收目录无效");
                    Isolated = true;
                }
            }
            return;
        }
        if (!Path.IsPathFullyQualified(root) || !Path.IsPathFullyQualified(discovery) ||
            File.ReadAllText(Path.Combine(root, ".brimdeck-relay-acceptance")) != "brimdeck-relay-acceptance-v1")
            throw new InvalidDataException("隔离验收目录标记无效");
        DataHome.UseDefault(Path.GetFullPath(root)); Isolated = true; Discovery = discovery;
    }
    internal static string DiscoveryPath => Discovery ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cc-switch", "brimdeck-bridge.json");
}
