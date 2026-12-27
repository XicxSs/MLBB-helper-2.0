using System.Globalization;
using System.Text.Json;
using MlbbHelper.Models;

namespace MlbbHelper.Services;

public enum UpdateResult { Updated, UpToDate, Offline }

/// <summary>Loads the hero catalogue and per-hero ranked data from public community APIs.</summary>
public sealed class DataService
{
    public static DataService Instance { get; } = new();

    const string DexBase = "https://mlbbdex.com/api/v1";
    const string StatsBase = "https://www.mlbbstats.com/api";
    static readonly TimeSpan CatalogueRefreshInterval = TimeSpan.FromHours(24);
    static readonly TimeSpan MetaRefreshInterval = TimeSpan.FromHours(24);
    static readonly HttpClient Http = CreateClient();
    static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };

    readonly SemaphoreSlim _catalogueLock = new(1, 1);
    readonly Dictionary<string, SemaphoreSlim> _metaLocks = new(StringComparer.OrdinalIgnoreCase);
    readonly object _metaLockGate = new();

    public HeroData Data { get; private set; } = new();
    string CachePath => Path.Combine(FileSystem.AppDataDirectory, "heroes_cache.json");
    string MetaDirectory => Path.Combine(FileSystem.AppDataDirectory, "hero_meta");

    DataService() { }

    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(18) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("MLBBHelper/2.0 (Android; public data client)");
        return client;
    }

    public async Task LoadAsync()
    {
        HeroData? data = await TryReadJsonAsync<HeroData>(CachePath);
        if (data is null)
        {
            try
            {
                await using var stream = await FileSystem.OpenAppPackageFileAsync("heroes.json");
                using var reader = new StreamReader(stream);
                data = JsonSerializer.Deserialize<HeroData>(await reader.ReadToEndAsync(), JsonOptions);
            }
            catch { data = new HeroData(); }
        }

        Data = data ?? new HeroData();
        PrepareHeroes(Data.Heroes);
    }

    /// <summary>Refreshes the catalogue daily; the provider itself maintains the live data feed.</summary>
    public async Task<UpdateResult> UpdateAsync(bool force = false)
    {
        await _catalogueLock.WaitAsync();
        try
        {
            if (!force && IsFresh(Data.Updated, CatalogueRefreshInterval)) return UpdateResult.UpToDate;

            var json = await Http.GetStringAsync($"{StatsBase}/heroes");
            var patchTask = TryGetStringAsync($"{StatsBase}/patches");
            var patchJson = await patchTask;
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("heroes", out var heroesElement) || heroesElement.ValueKind != JsonValueKind.Array)
                return UpdateResult.Offline;

            var heroes = new List<Hero>();
            foreach (var item in heroesElement.EnumerateArray())
            {
                var slug = ReadString(item, "slug");
                var name = ReadString(item, "name");
                if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(name)) continue;

                heroes.Add(new Hero
                {
                    Id = slug,
                    Name = name,
                    NameEn = name,
                    Role = ReadStringArray(item, "roles"),
                    Lane = ReadStringArray(item, "lanes"),
                    Image = MakeStatsUrl(ReadString(item, "portrait")),
                    ImageUrl = MakeStatsUrl(ReadString(item, "portrait"))
                });
            }

            if (heroes.Count < 50) return UpdateResult.Offline;
            Data = new HeroData
            {
                Patch = GetLatestPatch(patchJson) ?? "Live",
                Updated = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                Source = "MLBBStats hero catalogue; MLBB Dex ranked counters/builds",
                Heroes = heroes.OrderBy(h => h.Name, StringComparer.CurrentCultureIgnoreCase).ToList()
            };
            await WriteJsonAsync(CachePath, Data);
            return UpdateResult.Updated;
        }
        catch
        {
            return UpdateResult.Offline;
        }
        finally
        {
            _catalogueLock.Release();
        }
    }

    /// <summary>Loads measured counters and ranked builds for one hero/rank, with a 24-hour offline cache.</summary>
    public async Task<HeroMeta> GetHeroMetaAsync(Hero hero, string rank, bool force = false)
    {
        rank = NormalizeRank(rank);
        var path = MetaPath(hero.Id, rank);
        var cached = await TryReadJsonAsync<HeroMeta>(path);
        if (!force && cached is not null && IsFresh(cached.Updated, MetaRefreshInterval)) return cached;

        var gate = GetMetaSemaphore(hero.Id + ":" + rank);
        await gate.WaitAsync();
        try
        {
            cached = await TryReadJsonAsync<HeroMeta>(path);
            if (!force && cached is not null && IsFresh(cached.Updated, MetaRefreshInterval)) return cached;

            var slug = Uri.EscapeDataString(hero.Id);
            var countersTask = Http.GetStringAsync($"{DexBase}/heroes/{slug}/counters");
            var buildsTask = Http.GetStringAsync($"{DexBase}/heroes/{slug}/builds");
            await Task.WhenAll(countersTask, buildsTask);

            var meta = new HeroMeta
            {
                HeroId = hero.Id,
                Rank = rank,
                Updated = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                Source = "MLBB Dex · ranked match statistics",
                Counters = ParseCounters(await countersTask, rank, "weak"),
                GoodAgainst = ParseCounters(await countersTask, rank, "strong"),
                Builds = ParseBuilds(await buildsTask, rank)
            };
            await WriteJsonAsync(path, meta);
            return meta;
        }
        catch (Exception ex)
        {
            if (cached is not null)
            {
                cached.IsStale = true;
                cached.Error = "Не удалось обновить данные; показан сохранённый результат.";
                return cached;
            }
            return new HeroMeta
            {
                HeroId = hero.Id,
                Rank = rank,
                Error = "Нет соединения с источником. Попробуйте обновить позже.",
                Source = "MLBB Dex",
                IsStale = true
            };
        }
        finally
        {
            gate.Release();
        }
    }

    public List<Hero> Search(string query)
    {
        var normalized = Normalize(query);
        var heroes = Data.Heroes.AsEnumerable();
        if (normalized.Length > 0)
            heroes = heroes.Where(h => Normalize(h.Name).Contains(normalized) || Normalize(h.NameEn).Contains(normalized) || Normalize(h.Role).Contains(normalized) || Normalize(h.Lane).Contains(normalized));

        return heroes.OrderBy(h => Normalize(h.Name).StartsWith(normalized, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(h => h.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public Hero? Find(string id) => Data.Heroes.FirstOrDefault(h => string.Equals(h.Id, id, StringComparison.OrdinalIgnoreCase));

    static List<CounterView> ParseCounters(string json, string rank, string relation)
    {
        var result = new List<CounterView>();
        using var document = JsonDocument.Parse(json);
        if (!TryData(document.RootElement, out var data) || !data.TryGetProperty(rank, out var rankData) || !rankData.TryGetProperty(relation, out var entries))
            return result;

        foreach (var entry in entries.EnumerateArray())
        {
            var slug = ReadString(entry, "slug");
            if (string.IsNullOrWhiteSpace(slug)) continue;
            var advantage = ReadDouble(entry, "advantage");
            var target = Instance.Find(slug);
            if (target is null) continue;
            result.Add(new CounterView
            {
                Hero = target,
                Advantage = Math.Abs(advantage),
                Reason = relation == "weak"
                    ? $"Контрит героя на {Math.Abs(advantage):0.0} п.п."
                    : $"Герой сильнее на {Math.Abs(advantage):0.0} п.п."
            });
        }
        return result;
    }

    static List<Build> ParseBuilds(string json, string rank)
    {
        var result = new List<Build>();
        using var document = JsonDocument.Parse(json);
        if (!TryData(document.RootElement, out var data)) return result;

        foreach (var laneProperty in data.EnumerateObject())
        {
            if (laneProperty.Value.ValueKind != JsonValueKind.Object) continue;
            var rankName = laneProperty.Value.TryGetProperty(rank, out _) ? rank : "all";
            if (!laneProperty.Value.TryGetProperty(rankName, out var entries) || entries.ValueKind != JsonValueKind.Array) continue;

            foreach (var entry in entries.EnumerateArray().Take(3))
            {
                var items = ReadStringArray(entry, "items").Split("; ", StringSplitOptions.RemoveEmptyEntries).ToList();
                if (items.Count == 0) continue;
                result.Add(new Build
                {
                    Title = $"{laneProperty.Name} · {RankLabel(rankName)}",
                    Lane = laneProperty.Name,
                    Rank = rankName,
                    Items = items,
                    Talents = ReadStringArray(entry, "talents").Split("; ", StringSplitOptions.RemoveEmptyEntries).ToList(),
                    Emblem = ReadString(entry, "emblem"),
                    Spell = ReadString(entry, "spell"),
                    WinRate = ReadDouble(entry, "winRate"),
                    PickRate = ReadDouble(entry, "pickRate")
                });
            }
        }

        return result.OrderByDescending(b => b.PickRate).ThenByDescending(b => b.WinRate).ToList();
    }

    static bool TryData(JsonElement root, out JsonElement data)
    {
        data = default;
        return root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out data) && data.ValueKind == JsonValueKind.Object;
    }

    static string ReadString(JsonElement item, string key) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";

    static string ReadStringArray(JsonElement item, string key) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Array
            ? string.Join("; ", value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()))
            : "";

    static double ReadDouble(JsonElement item, string key) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(key, out var value) && value.TryGetDouble(out var number) ? number : 0;

    static string NormalizeRank(string rank) => rank.Trim().ToLowerInvariant() switch
    {
        "epic" => "epic",
        "legend" => "legend",
        "mythic" => "mythic",
        "honor" => "honor",
        "glory" => "glory",
        _ => "all"
    };

    static string RankLabel(string rank) => rank switch
    {
        "epic" => "Эпик",
        "legend" => "Легенда",
        "mythic" => "Мифик",
        "honor" => "Мифическая честь",
        "glory" => "Мифическая слава",
        _ => "Все ранги"
    };

    static string MakeStatsUrl(string path) =>
        string.IsNullOrWhiteSpace(path) ? "" : path.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? path : "https://www.mlbbstats.com" + path;

    void PrepareHeroes(IEnumerable<Hero> heroes)
    {
        foreach (var hero in heroes)
        {
            if (string.IsNullOrWhiteSpace(hero.NameEn)) hero.NameEn = hero.Name;
            hero.ImageUrl = MakeStatsUrl(hero.Image);
        }
    }

    SemaphoreSlim GetMetaSemaphore(string key)
    {
        lock (_metaLockGate)
        {
            if (!_metaLocks.TryGetValue(key, out var gate)) _metaLocks[key] = gate = new SemaphoreSlim(1, 1);
            return gate;
        }
    }

    string MetaPath(string heroId, string rank) => Path.Combine(MetaDirectory, $"{heroId}_{rank}.json");
    static string Normalize(string value) => value.Trim().ToLowerInvariant().Replace('ё', 'е');

    static async Task<string?> TryGetStringAsync(string url)
    {
        try { return await Http.GetStringAsync(url); }
        catch { return null; }
    }

    static string? GetLatestPatch(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("patches", out var patches) && patches.ValueKind == JsonValueKind.Array && patches.GetArrayLength() > 0
                ? ReadString(patches[0], "version")
                : null;
        }
        catch { return null; }
    }

    static bool IsFresh(string updated, TimeSpan lifetime) =>
        DateTimeOffset.TryParse(updated, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var timestamp) &&
        DateTimeOffset.UtcNow - timestamp < lifetime;

    static async Task<T?> TryReadJsonAsync<T>(string path)
    {
        try
        {
            if (!File.Exists(path)) return default;
            return JsonSerializer.Deserialize<T>(await File.ReadAllTextAsync(path), JsonOptions);
        }
        catch { return default; }
    }

    async Task WriteJsonAsync<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(value, JsonOptions));
        }
        catch { /* Cached data is best-effort; do not break the UI when storage is unavailable. */ }
    }
}
