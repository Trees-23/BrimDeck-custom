using System.IO;
using System.Text.Json;

namespace BrimDeck;

internal static class RelayMigrationReview
{
    // Read-only utility used before activation. It does not start WPF, update
    // providers, refresh credentials, or write either original application's data.
    internal static int Verify(string root)
    {
        try
        {
            if (!Path.IsPathFullyQualified(root) || File.ReadAllText(Path.Combine(root, ".relay-backup-owned")) != "relay-backup-v1") return 2;
            using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"private-manifest.json")));
            var info=manifest.RootElement;
            string cc=info.GetProperty("ccSwitchSource").GetString()!,brim=info.GetProperty("brimDeckActual").GetString()!;
            bool SameFile(string source,string copy) => File.Exists(source)==File.Exists(copy) && (!File.Exists(source) ||
                System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(source)).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(copy))));
            foreach(string name in new[]{"settings.json","codex-login-stash.json","live-state.json"})
                if(!SameFile(Path.Combine(cc,name),Path.Combine(root,"snapshot","cc-switch",name))) return 3;
            foreach(string name in new[]{"settings.json","secrets.dat"})
                if(!SameFile(Path.Combine(brim,name),Path.Combine(root,"snapshot","brimdeck-actual",name))) return 3;
            var desktop=new Native.DesktopSources();
            var original=Path.Combine(cc,"cc-switch.db");var copied=Path.Combine(root,"snapshot","cc-switch","cc-switch.db");
            const string tables="SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
            var a=desktop.QueryDatabase(original,tables)??throw new IOException();
            var b=desktop.QueryDatabase(copied,tables)??throw new IOException();
            if(JsonSerializer.Serialize(a)!=JsonSerializer.Serialize(b))return 4;
            foreach(var table in b.Select(row=>row[0]!).Where(name=>name is "providers" or "settings" || name.Contains("account",StringComparison.OrdinalIgnoreCase) || name.Contains("credential",StringComparison.OrdinalIgnoreCase)))
            {
                string sql="SELECT * FROM \""+table.Replace("\"","\"\"")+"\"";
                string Rows(string database)=>string.Join('\n',(desktop.QueryDatabase(database,sql)??throw new IOException()).Select(row=>JsonSerializer.Serialize(row)).Order(StringComparer.Ordinal));
                if(Rows(original)!=Rows(copied))return 4;
            }
            return 0;
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException){return 2;}
    }
}
