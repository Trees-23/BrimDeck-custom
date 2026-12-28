using System.Text.Json;

namespace BrimDeck.Core;

public sealed record CcSwitchPeriod(int Days, decimal? ActualCost, decimal? TotalTokens, decimal? Requests);

public static class CcSwitchPresentation
{
    public static string CompactCount(decimal value)
    {
        decimal scale = Math.Abs(value);
        string suffix = scale >= 1_000_000_000m ? "B" : scale >= 1_000_000m ? "M" : scale >= 1_000m ? "K" : "";
        decimal divisor = suffix switch { "B" => 1_000_000_000m, "M" => 1_000_000m, "K" => 1_000m, _ => 1m };
        decimal number = decimal.Round(value / divisor, 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(number) >= 1000 && suffix is "K" or "M") { number /= 1000; suffix = suffix == "K" ? "M" : "B"; }
        return number.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + suffix;
    }
    public static IReadOnlyList<DashboardColumn> Columns(CcSwitchSession session) => session.Displays.State.Groups
        .Where(group => group.Environment == session.Displays.State.Environment)
        .Select(group => session.Displays.State.Displays.Single(row => row.Id == group.SelectedDisplay))
        .Select(display => Column(session, display)).ToList();

    private static DashboardColumn Column(CcSwitchSession session, CcSwitchDisplay display)
    {
        var provider = session.Catalog?.Provider(display.Reference);
        var id = display.Reference.Tool == "claude" ? ProviderId.Claude : ProviderId.Codex;
        var entry = new AppEntry { InstanceId = display.Id, QuotaSource = id, DisplayName = (id == ProviderId.Claude ? "Claude" : "Codex") + " · " + (provider?.Name ?? "配置不可用"), BalanceTarget = null };
        var reading = session.Reading(display.Reference);
        var snapshot = reading is null ? new ProviderSnapshot(id) { Status = "等待更新", StatusLabel = "等待更新" } : Snapshot(id, reading);
        var error = session.ReadingError(display.Reference);
        if (provider is null) error = "provider_missing";
        if (!session.Online) error = session.Error ?? "bridge_offline";
        if (error is not null)
        {
            snapshot.Status = Message(error); snapshot.StatusLabel = snapshot.Status; snapshot.IsStale = true;
            if (reading is not null) snapshot.LastSeenAt = reading.Time;
        }
        var usage = session.History(display.Reference)?.Copy() ?? snapshot;
        if (!session.Online && !ReferenceEquals(usage, snapshot)) { usage.IsStale = true; usage.LastSeenAt = reading?.Time; }
        return new(entry, snapshot, usage);
    }

    public static ProviderSnapshot Snapshot(ProviderId id, CcSwitchReading reading)
    {
        var snapshot = new ProviderSnapshot(id) { Metrics = [], LiveQuota = true, QuotaTime = reading.Time, Status = "", StatusLabel = "", IsStale = reading.Stale, LastSeenAt = reading.Stale ? reading.Time : null };
        var value = reading.Quota;
        if (value.Official)
        {
            snapshot.Plan = value.Subscription.Get("planName").Text();
            var tiers = value.Subscription.Get("tiers");
            if (tiers.ValueKind == JsonValueKind.Array)
                foreach (var tier in tiers.EnumerateArray())
                {
                    var name = tier.Get("name").Text();
                    int? minutes = name.StartsWith("five_hour", StringComparison.Ordinal) ? 300 : name.StartsWith("seven_day", StringComparison.Ordinal) ? 10080 : null;
                    string label = name switch { "five_hour" => "5 小时", "seven_day" => "每周", _ => name.Replace("seven_day_", "每周 · ").Replace('_', ' ') };
                    if (tier.Get("utilization").Number() is not { } percent) continue;
                    DateTimeOffset? reset = DateTimeOffset.TryParse(tier.Get("resetsAt").Text(), out var parsed) ? parsed : null;
                    snapshot.Metrics.Add(new(MetricKind.Percent, label) { Id = name, Percent = percent, Window = minutes, ResetAt = reset });
                }
            var credits = Decimal(value.Subscription.Get("creditsBalance"));
            if (credits is not null) snapshot.Metrics.Add(new(MetricKind.Balance, "Credits") { Id = "credits", Amount = credits, Currency = "USD" });
            var extra = value.Subscription.Get("extraUsage");
            if (extra.Get("isEnabled").ValueKind == JsonValueKind.True && extra.Get("utilization").Number() is { } extraPercent)
                snapshot.Metrics.Add(new(MetricKind.Percent, "额外用量") { Id = "extra-usage", Percent = extraPercent });
        }
        else
        {
            var data = value.Balance.Get("data");
            if (data.ValueKind == JsonValueKind.Array)
                foreach (var row in data.EnumerateArray())
                {
                    if (Decimal(row.Get("remaining")) is not { } remaining) continue;
                    string unit = row.Get("unit").Text();
                    snapshot.Metrics.Add(new(MetricKind.Balance, "余额") { Id = "balance-" + snapshot.Metrics.Count, Amount = remaining, Total = Decimal(row.Get("total")), Used = Decimal(row.Get("used")),
                        Currency = unit is "$" or "USD" ? "USD" : unit is "CNY" or "¥" ? "CNY" : "", Unit = unit is "credits" or "tokens" ? unit : "" });
                }
            if (value.Balance.Get("available").ValueKind != JsonValueKind.True) { snapshot.Status = "余额暂不可用"; snapshot.StatusLabel = snapshot.Status; }
        }
        return snapshot;
    }

    private static decimal? Decimal(JsonElement value) => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) ? number : null;
    public static CcSwitchPeriod? Period(CcSwitchReading? reading, int days)
    {
        var items = reading?.Quota.Periods.Get("items") ?? default;
        if (items.ValueKind != JsonValueKind.Array) return null;
        foreach (var row in items.EnumerateArray())
            if (row.Get("days").Number() == days) return new(days, Decimal(row.Get("actualCost")), Decimal(row.Get("totalTokens")), Decimal(row.Get("requests")));
        return null;
    }
    public static string Message(string code) => code switch
    {
        "bridge_offline" => "请打开 CC Switch", "bridge_denied" => "无法访问 CC Switch", "provider_missing" => "配置已删除或环境已变更",
        "revision_conflict" => "配置已变化，请刷新后重试", "result_unknown" or "switch_not_confirmed" => "使用结果待确认，请刷新查看",
        "environment_restart_required" => "请重启对应环境中已运行的终端或会话", "official_login_not_active" => "请先在对应环境使用此官方登录",
        "unauthorized" => "此 Key 无权查询用量", "unsupported" => "此站点暂不支持日期用量", "quota_unavailable" => "额度暂不可用",
        _ => "联动暂不可用，请刷新重试"
    };
}
