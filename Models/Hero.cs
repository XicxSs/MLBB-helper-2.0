using System.Text.Json.Serialization;

namespace MlbbHelper.Models;

public class HeroData
{
    public string Patch { get; set; } = "";
    public string Updated { get; set; } = "";
    public string Source { get; set; } = "";
    public List<Hero> Heroes { get; set; } = new();
}

public class Hero
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string Role { get; set; } = "";
    public string Lane { get; set; } = "";
    public string Image { get; set; } = "";
    public string Weakness { get; set; } = "";
    public List<string> Counters { get; set; } = new();
    public List<Build> Builds { get; set; } = new();

    [JsonIgnore] public string? ImageUrl { get; set; }
    [JsonIgnore] public string Initial => string.IsNullOrEmpty(Name) ? "?" : Name[..1];
}

public class Build
{
    public string Title { get; set; } = "";
    public string Lane { get; set; } = "";
    public string Rank { get; set; } = "";
    public List<string> Items { get; set; } = new();
    public List<string> Talents { get; set; } = new();
    public string Emblem { get; set; } = "";
    public string Spell { get; set; } = "";
    public double WinRate { get; set; }
    public double PickRate { get; set; }
    public string PlayerName { get; set; } = "";

    [JsonIgnore]
    public string TalentSummary => string.Join(" · ", Talents);

    [JsonIgnore]
    public string Extra
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Emblem)) parts.Add($"Эмблема: {Emblem}");
            if (!string.IsNullOrWhiteSpace(Spell)) parts.Add($"Заклинание: {Spell}");
            if (WinRate > 0) parts.Add($"Победы: {WinRate:0.0}%");
            if (PickRate > 0) parts.Add($"Выбор: {PickRate:0.0}%");
            return string.Join("  •  ", parts);
        }
    }
}

public class CounterView
{
    public Hero Hero { get; set; } = null!;
    public string Reason { get; set; } = "";
    public double Advantage { get; set; }
}

public class HeroMeta
{
    public string HeroId { get; set; } = "";
    public string Rank { get; set; } = "all";
    public string Updated { get; set; } = "";
    public string Source { get; set; } = "";
    public bool IsStale { get; set; }
    public string? Error { get; set; }
    public List<CounterView> Counters { get; set; } = new();
    public List<CounterView> GoodAgainst { get; set; } = new();
    public List<Build> Builds { get; set; } = new();
}
