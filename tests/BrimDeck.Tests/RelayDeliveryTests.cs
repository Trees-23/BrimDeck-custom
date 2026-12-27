using System.Text.Json;
using BrimDeck.Core;

internal static class RelayDeliveryTests
{
    internal static async Task Run(string root, Action<string, bool> check)
    {
        string folder=Path.Combine(root,"delivery"), data=Path.Combine(root,"delivery-data"), cc=Path.Combine(root,"delivery-cc");
        Directory.CreateDirectory(folder);Directory.CreateDirectory(data);Directory.CreateDirectory(cc);
        check("delivery absent marker keeps original startup",RelayDeliveryProfile.Read(folder) is null);
        var value=new RelayDeliveryProfile(1,"brimdeck","trees-relay",data,cc,"manual");
        var options=new JsonSerializerOptions{PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
        string profile=Path.Combine(folder,"relay-profile.json");
        File.WriteAllText(profile,JsonSerializer.Serialize(value,options));
        bool Refused(){try{RelayDeliveryProfile.Read(folder);return false;}catch(Exception ex)when(ex is IOException or InvalidDataException or JsonException){return true;}}
        check("delivery never falls back to original data on missing ownership marker",Refused());
        File.WriteAllText(Path.Combine(data,".relay-data-owned"),"relay-data-v1:brimdeck");
        File.WriteAllText(Path.Combine(cc,".relay-data-owned"),"relay-data-v1:cc-switch");
        check("delivery reads explicit separate data and custom discovery directory",RelayDeliveryProfile.Read(folder)==value);
        foreach(var bad in new[]{value with{UpdateMode="official"},value with{ProfileId="../original"},value with{DataDirectory="relative"},value with{Application="cc-switch"}})
        {
            File.WriteAllText(profile,JsonSerializer.Serialize(bad,options));
            check("delivery refuses invalid profile "+bad.UpdateMode+bad.ProfileId+bad.Application+bad.DataDirectory.Length,Refused());
        }
        File.WriteAllText(profile,"{broken");check("delivery damaged JSON refuses without silent reset",Refused());
        var backend=new ManualRelayUpdates("1.0");
        check("delivery manual updater never checks official network or offers installation",await backend.CheckAsync(CancellationToken.None) is null && !backend.CanInstall && backend.PendingRelease is null);
        bool blocked=false;try{backend.PrepareRestart();}catch(InvalidOperationException){blocked=true;}
        check("delivery manual updater refuses installer restart",blocked);
    }
}
