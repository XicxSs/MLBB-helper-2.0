using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MlbbHelper.Models;

namespace MlbbHelper.Services;

public enum UpdateResult
{
    Updated,
    UpToDate,
    Offline
}

public sealed class DataService
{
    const string ApiBase = "https://mlbbdex.com/api/v1";
    const string PortraitBase = "https://mlbbdex.com/visuels/heros/";
    static readonly HttpClient Http = CreateHttpClient();
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
    static readonly ConcurrentDictionary<string, ImageSource> ItemImageSources = new(StringComparer.OrdinalIgnoreCase);
    static readonly ConcurrentDictionary<string, DateTimeOffset> DetailRefreshTimes = new(StringComparer.OrdinalIgnoreCase);
    static readonly ConcurrentDictionary<string, SemaphoreSlim> DetailRefreshLocks = new(StringComparer.OrdinalIgnoreCase);
    static readonly TimeSpan DetailRefreshTtl = TimeSpan.FromMinutes(30);
    static readonly TimeSpan FailedRefreshTtl = TimeSpan.FromMinutes(1);

    public static DataService Instance { get; } = new();
    public HeroData Data { get; private set; } = new();

    string CachePath => Path.Combine(FileSystem.AppDataDirectory, "heroes-cache.json");

    static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MLBBHelper", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    public async Task LoadAsync()
    {
        HeroData? cached = null;
        try
        {
            if (File.Exists(CachePath))
                cached = ParseData(await File.ReadAllTextAsync(CachePath));
        }
        catch
        {
        }

        if (cached is null || cached.Heroes.Count == 0)
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync("heroes.json");
            using var reader = new StreamReader(stream);
            cached = ParseData(await reader.ReadToEndAsync());
        }

        Data = cached ?? new HeroData();
        NormalizeData();
    }

    public async Task<UpdateResult> UpdateCatalogAsync()
    {
        var catalogTask = TryGetStringAsync($"{ApiBase}/heroes");
        var patchesTask = TryGetStringAsync($"{ApiBase}/patches");
        await Task.WhenAll(catalogTask, patchesTask);

        var catalogJson = await catalogTask;
        var patchesJson = await patchesTask;
        var gotResponse = catalogJson is not null || patchesJson is not null;
        var changed = false;

        if (catalogJson is not null)
            changed |= MergeCatalog(catalogJson);
        if (patchesJson is not null)
            changed |= MergeLatestPatch(patchesJson);

        if (changed)
            await SaveCacheAsync();

        if (!gotResponse)
            return UpdateResult.Offline;

        return changed ? UpdateResult.Updated : UpdateResult.UpToDate;
    }

    public async Task<bool> RefreshHeroDetailsAsync(Hero hero, string rank = "all")
    {
        var cacheKey = $"{hero.Id}:{rank}";
        var refreshLock = DetailRefreshLocks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await refreshLock.WaitAsync();
        try
        {
            if (DetailRefreshTimes.TryGetValue(cacheKey, out var lastRefresh)
                && DateTimeOffset.UtcNow - lastRefresh < DetailRefreshTtl)
                return false;

            var countersTask = TryGetStringAsync($"{ApiBase}/heroes/{Uri.EscapeDataString(hero.Id)}/counters");
            var buildsTask = TryGetStringAsync($"{ApiBase}/heroes/{Uri.EscapeDataString(hero.Id)}/builds");
            await Task.WhenAll(countersTask, buildsTask);

            var countersJson = await countersTask;
            var buildsJson = await buildsTask;
            var changed = false;

            if (countersJson is not null)
                changed |= MergeCounters(hero, countersJson, rank);
            if (buildsJson is not null)
                changed |= MergeBuilds(hero, buildsJson, rank);

            var ttl = countersJson is null && buildsJson is null ? FailedRefreshTtl : DetailRefreshTtl;
            DetailRefreshTimes[cacheKey] = DateTimeOffset.UtcNow - (DetailRefreshTtl - ttl);
            if (changed)
                await SaveCacheAsync();

            return changed;
        }
        finally
        {
            refreshLock.Release();
        }
    }

    public List<Hero> Search(string query, string laneCode = "")
    {
        var normalizedQuery = Normalize(query);
        IEnumerable<Hero> candidates = Data.Heroes;

        if (!string.IsNullOrWhiteSpace(laneCode))
            candidates = candidates.Where(hero => hero.Lanes.Contains(laneCode, StringComparer.OrdinalIgnoreCase));

        if (normalizedQuery.Length == 0)
            return candidates.OrderBy(hero => hero.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

        return candidates
            .Where(hero => hero.SearchIndex.Contains(normalizedQuery, StringComparison.Ordinal))
            .OrderBy(hero => IsPrefix(hero, normalizedQuery) ? 0 : 1)
            .ThenBy(hero => hero.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public Hero? Find(string id) => Data.Heroes.FirstOrDefault(hero =>
        string.Equals(hero.Id, id, StringComparison.OrdinalIgnoreCase));

    public List<CounterView> GetCounters(Hero hero, string rank = "all")
    {
        return GetRankedItems(hero.Counters, rank, counter => counter.Rank)
            .Where(counter => counter.Advantage > 0 && Find(counter.HeroId) is not null)
            .OrderByDescending(counter => counter.Advantage)
            .Select(counter => new CounterView
            {
                Hero = Find(counter.HeroId)!,
                SelectedHero = hero,
                Advantage = counter.Advantage,
                Rank = counter.Rank,
                IsCounter = true,
                Reason = CounterExplanationService.Explain(hero, Find(counter.HeroId)!, opponentCountersSelectedHero: true)
            })
            .ToList();
    }

    public List<CounterView> GetGoodAgainst(Hero hero, string rank = "all")
    {
        return GetRankedItems(hero.GoodAgainst, rank, counter => counter.Rank)
            .Where(counter => counter.Advantage > 0 && Find(counter.HeroId) is not null)
            .OrderByDescending(counter => counter.Advantage)
            .Select(counter => new CounterView
            {
                Hero = Find(counter.HeroId)!,
                SelectedHero = hero,
                Advantage = counter.Advantage,
                Rank = counter.Rank,
                IsCounter = false,
                Reason = CounterExplanationService.Explain(hero, Find(counter.HeroId)!, opponentCountersSelectedHero: false)
            })
            .ToList();
    }

    public List<Build> GetBuilds(Hero hero, string rank = "all") =>
        GetRankedItems(hero.Builds, rank, build => build.Rank);

    public List<BuildCardView> GetBuildCards(Hero hero, string rank = "all") =>
        GetRankedItems(hero.Builds, rank, build => build.Rank)
        .Select(build =>
        {
            var coreItems = build.Items.Take(3).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var completeItems = coreItems.Concat(GetCompletionItems(build.Lane, hero)
                    .Where(name => !coreItems.Contains(name, StringComparer.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(6 - coreItems.Count))
                .ToList();
            return new BuildCardView
            {
                Build = build,
                Items = completeItems.Select((name, index) => new BuildItemView
                {
                    Name = GameLocalization.ItemName(name),
                    Image = GetItemImage(name),
                    IsCore = index < coreItems.Count
                }).ToList()
            };
        })
        .ToList();

    static List<T> GetRankedItems<T>(IEnumerable<T> items, string requestedRank, Func<T, string> rankSelector)
    {
        var exactRank = items.Where(item => string.Equals(rankSelector(item), requestedRank, StringComparison.OrdinalIgnoreCase)).ToList();
        if (exactRank.Count > 0 || string.Equals(requestedRank, "all", StringComparison.OrdinalIgnoreCase))
            return exactRank;

        return items.Where(item => string.Equals(rankSelector(item), "all", StringComparison.OrdinalIgnoreCase)).ToList();
    }

    static IEnumerable<string> GetCompletionItems(string lane, Hero hero)
    {
        var candidates = lane.ToLowerInvariant() switch
        {
            "mid" => new[] { "Arcane Boots", "Genius Wand", "Divine Glaive", "Holy Crystal", "Winter Crown", "Immortality" },
            "gold" => new[] { "Swift Boots", "Windtalker", "Berserker's Fury", "Malefic Roar", "Wind of Nature", "Immortality" },
            "jungle" => new[] { "Rapid Boots", "Hunter Strike", "Blade of Despair", "Malefic Roar", "Immortality", "Rose Gold Meteor" },
            "exp" => new[] { "Warrior Boots", "War Axe", "Queen's Wings", "Oracle", "Immortality", "Dominance Ice" },
            "roam" => new[] { "Tough Boots", "Dominance Ice", "Antique Cuirass", "Athena's Shield", "Immortality", "Oracle" },
            _ => Array.Empty<string>()
        };

        foreach (var item in candidates)
            if (Data.ItemImages.ContainsKey(item))
                yield return item;

        var roleFallback = hero.Roles.Contains("Mage", StringComparer.OrdinalIgnoreCase)
            ? new[] { "Arcane Boots", "Genius Wand", "Divine Glaive", "Winter Crown" }
            : hero.Roles.Contains("Marksman", StringComparer.OrdinalIgnoreCase)
                ? new[] { "Swift Boots", "Windtalker", "Malefic Roar", "Wind of Nature" }
                : new[] { "Warrior Boots", "War Axe", "Immortality", "Oracle" };
        foreach (var item in roleFallback)
            if (Data.ItemImages.ContainsKey(item))
                yield return item;
    }

    ImageSource GetItemImage(string name)
    {
        if (Data.ItemImages.TryGetValue(name, out var imageFile) && !string.IsNullOrWhiteSpace(imageFile))
        {
            var key = $"file:{imageFile}";
            return ItemImageSources.GetOrAdd(key, _ => ImageSource.FromFile(imageFile));
        }

        var imageUri = $"https://mlbbdex.com/visuels/objets/{Uri.EscapeDataString(ItemSlug(name))}.webp";
        var uriKey = $"uri:{imageUri}";
        return ItemImageSources.GetOrAdd(uriKey, _ => ImageSource.FromUri(new Uri(imageUri)));
    }

    static string ItemSlug(string name)
    {
        var normalized = name.Trim().ToLowerInvariant()
            .Replace("'s", "-s-", StringComparison.Ordinal)
            .Replace("'", "", StringComparison.Ordinal);
        var slug = new System.Text.StringBuilder(normalized.Length);
        var pendingSeparator = false;
        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingSeparator && slug.Length > 0)
                    slug.Append('-');
                slug.Append(character);
                pendingSeparator = false;
            }
            else
            {
                pendingSeparator = true;
            }
        }

        return slug.ToString();
    }

    static bool IsPrefix(Hero hero, string query) =>
        Normalize(hero.Name).StartsWith(query, StringComparison.Ordinal)
        || Normalize(hero.NameEn).StartsWith(query, StringComparison.Ordinal);

    async Task<string?> TryGetStringAsync(string url)
    {
        try
        {
            using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode)
                return null;
            return await response.Content.ReadAsStringAsync();
        }
        catch
        {
            return null;
        }
    }

    bool MergeCatalog(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!TryGetData(document.RootElement, out var payload) || payload.ValueKind != JsonValueKind.Array)
                return false;

            var changed = false;
            foreach (var item in payload.EnumerateArray())
            {
                var id = ReadString(item, "slug");
                var englishName = ReadString(item, "name");
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(englishName))
                    continue;

                var roles = ReadStrings(item, "roles");
                var lanes = ReadStrings(item, "lanes");
                var hero = Find(id);
                if (hero is null)
                {
                    hero = new Hero
                    {
                        Id = id,
                        Name = GameLocalization.HeroName(id, englishName),
                        NameEn = englishName,
                        Roles = roles,
                        Lanes = lanes,
                        ImageUrl = PortraitBase + Uri.EscapeDataString(id) + "/portrait.webp"
                    };
                    Data.Heroes.Add(hero);
                    changed = true;
                    continue;
                }

                var localizedName = GameLocalization.HeroName(id, englishName);
                if (hero.NameEn != englishName || hero.Name != localizedName)
                {
                    hero.NameEn = englishName;
                    hero.Name = localizedName;
                    changed = true;
                }

                if (!hero.Roles.SequenceEqual(roles, StringComparer.OrdinalIgnoreCase))
                {
                    hero.Roles = roles;
                    changed = true;
                }

                if (!hero.Lanes.SequenceEqual(lanes, StringComparer.OrdinalIgnoreCase))
                {
                    hero.Lanes = lanes;
                    changed = true;
                }

                if (string.IsNullOrWhiteSpace(hero.Image) && string.IsNullOrWhiteSpace(hero.ImageUrl))
                {
                    hero.ImageUrl = PortraitBase + Uri.EscapeDataString(id) + "/portrait.webp";
                    changed = true;
                }
            }

            return changed;
        }
        catch
        {
            return false;
        }
    }

    bool MergeLatestPatch(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!TryGetData(document.RootElement, out var payload))
                return false;

            JsonElement patch;
            if (payload.ValueKind == JsonValueKind.Array)
            {
                if (payload.GetArrayLength() == 0)
                    return false;
                patch = payload[0];
            }
            else if (payload.ValueKind == JsonValueKind.Object)
            {
                if (payload.TryGetProperty("patches", out var patches) && patches.ValueKind == JsonValueKind.Array)
                {
                    if (patches.GetArrayLength() == 0)
                        return false;
                    patch = patches[0];
                }
                else
                {
                    patch = payload;
                }
            }
            else
            {
                return false;
            }

            var version = ReadString(patch, "version");
            if (string.IsNullOrWhiteSpace(version) || Data.Patch == version)
                return false;

            Data.Patch = version;
            return true;
        }
        catch
        {
            return false;
        }
    }

    static bool MergeCounters(Hero hero, string json, string requestedRank)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!TryGetData(document.RootElement, out var payload) || payload.ValueKind != JsonValueKind.Object)
                return false;

            var allRanks = TryGetRank(payload, requestedRank, out var rankData, out var actualRank) ? rankData : default;
            if (allRanks.ValueKind != JsonValueKind.Object)
                return false;

            static List<HeroCounter> ReadCounterList(JsonElement rankData, string property, string selectedHeroId, string rank)
            {
                var counters = new List<HeroCounter>();
                if (!rankData.TryGetProperty(property, out var entries) || entries.ValueKind != JsonValueKind.Array)
                    return counters;

                foreach (var item in entries.EnumerateArray().Take(8))
                {
                    var id = ReadString(item, "slug");
                    if (string.IsNullOrWhiteSpace(id) || id == selectedHeroId)
                        continue;
                    var advantage = ReadDouble(item, "advantage");
                    if (advantage is null)
                        continue;

                    counters.Add(new HeroCounter
                    {
                        HeroId = id,
                        Advantage = Math.Round(Math.Abs(advantage.Value), 1),
                        Rank = rank
                    });
                }
                return counters;
            }

            var weak = ReadCounterList(allRanks, "weak", hero.Id, actualRank);
            var strong = ReadCounterList(allRanks, "strong", hero.Id, actualRank);
            if (weak.Count == 0 && strong.Count == 0)
                return false;
            hero.Counters = hero.Counters.Where(item => !string.Equals(item.Rank, actualRank, StringComparison.OrdinalIgnoreCase)).Concat(weak).ToList();
            hero.GoodAgainst = hero.GoodAgainst.Where(item => !string.Equals(item.Rank, actualRank, StringComparison.OrdinalIgnoreCase)).Concat(strong).ToList();
            return true;
        }
        catch
        {
            return false;
        }
    }

    static bool MergeBuilds(Hero hero, string json, string requestedRank)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!TryGetData(document.RootElement, out var payload) || payload.ValueKind != JsonValueKind.Object)
                return false;

            var builds = new List<Build>();
            foreach (var lane in hero.Lanes)
            {
                if (!payload.TryGetProperty(lane, out var laneData) || laneData.ValueKind != JsonValueKind.Object)
                    continue;

                if (!TryGetRank(laneData, requestedRank, out var rankData, out var rank) || rankData.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var item in rankData.EnumerateArray().Take(3))
                {
                    var items = ReadStrings(item, "items");
                    if (items.Count == 0)
                        continue;

                    var build = new Build
                    {
                        Title = $"{GameLocalization.LaneName(lane)} · {GameLocalization.RankName(rank)}",
                        Lane = lane,
                        Rank = rank,
                        Items = items,
                        Emblem = GameLocalization.EmblemName(ReadString(item, "emblem")),
                        Talents = ReadStrings(item, "talents").Select(GameLocalization.TalentName).ToList(),
                        Spell = GameLocalization.SpellName(ReadString(item, "spell")),
                        WinRate = ReadDouble(item, "winRate"),
                        PickRate = ReadDouble(item, "pickRate")
                    };
                    builds.Add(build);
                }
            }

            if (builds.Count == 0)
                return false;

            var loadedRanks = builds.Select(build => build.Rank).ToHashSet(StringComparer.OrdinalIgnoreCase);
            hero.Builds = hero.Builds.Where(build => !loadedRanks.Contains(build.Rank))
                .Concat(builds).ToList();
            return true;
        }
        catch
        {
            return false;
        }
    }

    static string ReadRankName(JsonElement laneData)
    {
        foreach (var rank in new[] { "all", "mythic", "honor", "glory", "legend", "epic" })
            if (laneData.TryGetProperty(rank, out var value) && value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > 0)
                return rank;

        foreach (var property in laneData.EnumerateObject())
            if (property.Value.ValueKind == JsonValueKind.Array && property.Value.GetArrayLength() > 0)
                return property.Name;

        return "all";
    }

    static bool TryGetRank(JsonElement ranks, out JsonElement selected)
    {
        foreach (var rank in new[] { "all", "mythic", "honor", "glory", "legend", "epic" })
        {
            if (ranks.TryGetProperty(rank, out selected)
                && selected.ValueKind is JsonValueKind.Object or JsonValueKind.Array
                && (selected.ValueKind != JsonValueKind.Array || selected.GetArrayLength() > 0))
                return true;
        }

        foreach (var property in ranks.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array
                && (property.Value.ValueKind != JsonValueKind.Array || property.Value.GetArrayLength() > 0))
            {
                selected = property.Value;
                return true;
            }
        }

        selected = default;
        return false;
    }

    static bool TryGetRank(JsonElement ranks, string requestedRank, out JsonElement selected, out string actualRank)
    {
        if (ranks.ValueKind == JsonValueKind.Object
            && ranks.TryGetProperty(requestedRank, out selected)
            && selected.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            && (selected.ValueKind != JsonValueKind.Array || selected.GetArrayLength() > 0))
        {
            actualRank = requestedRank;
            return true;
        }

        if (ranks.ValueKind == JsonValueKind.Object
            && ranks.TryGetProperty("all", out selected)
            && selected.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            && (selected.ValueKind != JsonValueKind.Array || selected.GetArrayLength() > 0))
        {
            actualRank = "all";
            return true;
        }

        selected = default;
        actualRank = "";
        return false;
    }

    static bool TryGetData(JsonElement root, out JsonElement payload)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out payload))
            return true;
        payload = default;
        return false;
    }

    static string ReadString(JsonElement element, string property)
    {
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String)
            return value.GetString()?.Trim() ?? "";
        return "";
    }

    static List<string> ReadStrings(JsonElement element, string property)
    {
        var values = new List<string>();
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(property, out var array)
            || array.ValueKind != JsonValueKind.Array)
            return values;

        foreach (var value in array.EnumerateArray())
            if (value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                values.Add(value.GetString()!.Trim());
        return values;
    }

    static double? ReadDouble(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
            return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number))
            return number;
        if (value.ValueKind == JsonValueKind.String
            && double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            return number;
        return null;
    }

    static HeroData? ParseData(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<HeroData>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    void NormalizeData()
    {
        Data.Heroes ??= new List<Hero>();
        Data.ItemImages ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Data.ItemImages = new Dictionary<string, string>(Data.ItemImages, StringComparer.OrdinalIgnoreCase);
        foreach (var hero in Data.Heroes)
        {
            hero.Roles ??= new List<string>();
            hero.Lanes ??= new List<string>();
            hero.Counters ??= new List<HeroCounter>();
            hero.GoodAgainst ??= new List<HeroCounter>();
            hero.Builds ??= new List<Build>();
        }
    }

    async Task SaveCacheAsync()
    {
        try
        {
            var json = JsonSerializer.Serialize(Data, JsonOptions);
            await File.WriteAllTextAsync(CachePath, json);
        }
        catch
        {
        }
    }

    static string Normalize(string value) => value.Trim().ToLowerInvariant().Replace('ё', 'е');
}
