using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.Maui.Controls;
using MlbbHelper.Services;

namespace MlbbHelper.Models;

public sealed class HeroData
{
    public string Patch { get; set; } = "";
    public string Updated { get; set; } = "";
    public string Source { get; set; } = "";
    public Dictionary<string, string> ItemImages { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<Hero> Heroes { get; set; } = new();
}

public sealed class Hero
{
    static readonly ConcurrentDictionary<string, ImageSource> PortraitSources = new(StringComparer.Ordinal);

    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string NameEn { get; set; } = "";
    public List<string> Roles { get; set; } = new();
    public List<string> Lanes { get; set; } = new();
    public string Image { get; set; } = "";
    public string? ImageUrl { get; set; }
    [JsonIgnore]
    public bool IsFavorite { get; set; }
    public List<HeroCounter> Counters { get; set; } = new();
    public List<HeroCounter> GoodAgainst { get; set; } = new();
    public List<Build> Builds { get; set; } = new();

    [JsonIgnore]
    public string RoleDisplay => Roles.Count == 0
        ? "Роль не указана"
        : string.Join(" · ", Roles.Select(GameLocalization.RoleName));

    [JsonIgnore]
    public string LaneDisplay => Lanes.Count == 0
        ? "Линия не указана"
        : string.Join(" · ", Lanes.Select(GameLocalization.LaneName));

    [JsonIgnore]
    public ImageSource Portrait
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ImageUrl))
                return PortraitSources.GetOrAdd($"uri:{ImageUrl}", _ => ImageSource.FromUri(new Uri(ImageUrl)));

            return PortraitSources.GetOrAdd($"file:{Image}", _ => ImageSource.FromFile(Image));
        }
    }

    [JsonIgnore]
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name[..1];

    [JsonIgnore]
    public string BuildLabel => Builds.Count == 0 ? "Сборки загрузятся в профиле" : $"Сборок: {Builds.Count}";

    [JsonIgnore]
    public string FavoriteGlyph => IsFavorite ? "★" : "☆";

    [JsonIgnore]
    public string SearchIndex => string.Join(' ', new[]
    {
        Name, NameEn, Id.Replace('-', ' '), RoleDisplay, LaneDisplay
    }).ToLowerInvariant().Replace('ё', 'е');
}

public sealed class HeroCounter
{
    public string HeroId { get; set; } = "";
    public double Advantage { get; set; }
    public string Rank { get; set; } = "all";
}

public sealed class Build
{
    public string Title { get; set; } = "";
    public string Lane { get; set; } = "";
    public string Rank { get; set; } = "all";
    public List<string> Items { get; set; } = new();
    public string Emblem { get; set; } = "";
    public List<string> Talents { get; set; } = new();
    public string Spell { get; set; } = "";
    public double? WinRate { get; set; }
    public double? PickRate { get; set; }

    [JsonIgnore]
    public string ItemsDisplay => Items.Count == 0 ? "Предметы не указаны" : string.Join("  •  ", Items);

    [JsonIgnore]
    public string Extra => string.Join("  •  ", new[]
    {
        string.IsNullOrWhiteSpace(Emblem) ? null : $"Эмблема: {Emblem}",
        string.IsNullOrWhiteSpace(Spell) ? null : $"Заклинание: {Spell}"
    }.Where(value => value is not null));

    [JsonIgnore]
    public string TalentDisplay => Talents.Count == 0 ? "" : $"Таланты: {string.Join(" · ", Talents)}";

    [JsonIgnore]
    public string StatisticsDisplay
    {
        get
        {
            var culture = CultureInfo.GetCultureInfo("ru-RU");
            var values = new List<string>();
            if (WinRate is > 0) values.Add($"Винрейт {WinRate.Value.ToString("0.#", culture)} %");
            if (PickRate is > 0) values.Add($"Выбор {PickRate.Value.ToString("0.#", culture)} %");
            return string.Join("  ·  ", values);
        }
    }
}

public sealed class CounterView
{
    public Hero Hero { get; set; } = null!;
    public Hero SelectedHero { get; set; } = null!;
    public double Advantage { get; set; }
    public string Rank { get; set; } = "all";
    public bool IsCounter { get; set; }
    public string Reason { get; set; } = "";

    [JsonIgnore]
    public string AdvantageText
    {
        get
        {
            var value = Advantage.ToString("0.#", CultureInfo.GetCultureInfo("ru-RU"));
            var rank = GameLocalization.RankName(Rank);
            return IsCounter
                ? $"{rank}: {Hero.Name} против {SelectedHero.Name} +{value} п. п."
                : $"{rank}: {SelectedHero.Name} против {Hero.Name} +{value} п. п.";
        }
    }
}

public sealed class BuildCardView
{
    public Build Build { get; set; } = new();
    public List<BuildItemView> Items { get; set; } = new();
}

public sealed class BuildItemView
{
    public string Name { get; set; } = "";
    public ImageSource Image { get; set; } = null!;
    public bool IsCore { get; set; }

    [JsonIgnore]
    public string SourceLabel => IsCore ? "ЯДРО" : "ДОБАВЛЕНО";
}
