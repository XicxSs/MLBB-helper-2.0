using System.Text.Json;
using MlbbHelper.Models;

namespace MlbbHelper.Services;

public static class Constants
{
    public const string Repo = "XicxSs/MLBB-helper-2.0";
    public const string RawBase = "https://raw.githubusercontent.com/" + Repo + "/main/";
    public const string DataUrl = RawBase + "Resources/Raw/heroes.json";

    // Вики, откуда автоматически берутся портреты героев
    public const string WikiApi = "https://mobile-legends.fandom.com/api.php";
}

public enum UpdateResult { Updated, UpToDate, Offline }

public class DataService
{
    public static DataService Instance { get; } = new();

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    static DataService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("MlbbHelper/1.0 (Android)");
    }

    string CachePath => Path.Combine(FileSystem.AppDataDirectory, "heroes_cache.json");
    string ImageCachePath => Path.Combine(FileSystem.AppDataDirectory, "image_cache.json");

    string _rawJson = "";
    Dictionary<string, string> _images = new();

    public HeroData Data { get; private set; } = new();

    public async Task LoadAsync()
    {
        LoadImageCache();

        HeroData? parsed = null;
        var raw = "";

        try
        {
            if (File.Exists(CachePath))
            {
                var cached = File.ReadAllText(CachePath);
                var p = Parse(cached);
                if (p != null && p.Heroes.Count > 0)
                {
                    parsed = p;
                    raw = cached.Trim();
                }
            }
        }
        catch { /* используем встроенные данные */ }

        if (parsed == null)
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("heroes.json");
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            parsed = Parse(json) ?? new HeroData();
            raw = json.Trim();
        }

        Data = parsed;
        _rawJson = raw;
        ApplyImages();
    }

    public async Task<UpdateResult> UpdateAsync()
    {
        try
        {
            var url = Constants.DataUrl + "?t=" + DateTime.UtcNow.Ticks;
            var json = (await Http.GetStringAsync(url)).Trim();
            var parsed = Parse(json);
            if (parsed == null || parsed.Heroes.Count == 0)
                return UpdateResult.Offline;

            if (json == _rawJson)
                return UpdateResult.UpToDate;

            File.WriteAllText(CachePath, json);
            Data = parsed;
            _rawJson = json;
            ApplyImages();
            return UpdateResult.Updated;
        }
        catch
        {
            return UpdateResult.Offline;
        }
    }

    static HeroData? Parse(string json)
    {
        try
        {
            var data = JsonSerializer.Deserialize<HeroData>(json, Options);
            if (data == null) return null;
            foreach (var hero in data.Heroes)
            {
                if (string.IsNullOrWhiteSpace(hero.Image)) continue;
                hero.ImageUrl = hero.Image.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? hero.Image
                    : Constants.RawBase + hero.Image;
            }
            return data;
        }
        catch
        {
            return null;
        }
    }

    // ---------- Картинки ----------

    void LoadImageCache()
    {
        try
        {
            if (File.Exists(ImageCachePath))
                _images = JsonSerializer.Deserialize<Dictionary<string, string>>(
                              File.ReadAllText(ImageCachePath)) ?? new();
        }
        catch
        {
            _images = new();
        }
    }

    void ApplyImages()
    {
        foreach (var hero in Data.Heroes)
        {
            if (string.IsNullOrEmpty(hero.ImageUrl) && _images.TryGetValue(hero.Id, out var url))
                hero.ImageUrl = url;
        }
    }

    // Ищет портреты героев на вики. Возвращает true, если найдены новые картинки.
    public async Task<bool> ResolveImagesAsync()
    {
        var missing = Data.Heroes.Where(h => string.IsNullOrEmpty(h.ImageUrl)).ToList();
        if (missing.Count == 0) return false;

        var changed = false;

        foreach (var batch in missing.Chunk(40))
        {
            try
            {
                var titles = string.Join("|", batch.Select(h => h.NameEn));
                var url = Constants.WikiApi +
                          "?action=query&format=json&prop=pageimages&piprop=thumbnail" +
                          "&pithumbsize=300&redirects=1&titles=" + Uri.EscapeDataString(titles);

                var json = await Http.GetStringAsync(url);
                using var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("query", out var query)) continue;

                var normalized = ReadAliases(query, "normalized");
                var redirects = ReadAliases(query, "redirects");

                var thumbs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (query.TryGetProperty("pages", out var pages))
                {
                    foreach (var page in pages.EnumerateObject())
                    {
                        if (page.Value.TryGetProperty("title", out var title) &&
                            page.Value.TryGetProperty("thumbnail", out var thumb) &&
                            thumb.TryGetProperty("source", out var source))
                        {
                            var t = title.GetString();
                            var s = source.GetString();
                            if (!string.IsNullOrEmpty(t) && !string.IsNullOrEmpty(s))
                                thumbs[t] = s;
                        }
                    }
                }

                foreach (var hero in batch)
                {
                    var name = hero.NameEn;
                    if (normalized.TryGetValue(name, out var n)) name = n;
                    if (redirects.TryGetValue(name, out var r)) name = r;

                    if (thumbs.TryGetValue(name, out var imageUrl))
                    {
                        hero.ImageUrl = imageUrl;
                        _images[hero.Id] = imageUrl;
                        changed = true;
                    }
                }
            }
            catch
            {
                // нет сети или вики не ответила: остаются буквы вместо картинок
            }
        }

        if (changed)
        {
            try { File.WriteAllText(ImageCachePath, JsonSerializer.Serialize(_images)); }
            catch { }
        }

        return changed;
    }

    static Dictionary<string, string> ReadAliases(JsonElement query, string key)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (query.TryGetProperty(key, out var array) && array.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in array.EnumerateArray())
            {
                var from = item.GetProperty("from").GetString();
                var to = item.GetProperty("to").GetString();
                if (from != null && to != null) result[from] = to;
            }
        }
        return result;
    }

    // ---------- Поиск и данные ----------

    static string Normalize(string s) => s.Trim().ToLowerInvariant().Replace('ё', 'е');

    public List<Hero> Search(string query)
    {
        var q = Normalize(query);
        var all = Data.Heroes.OrderBy(h => h.Name).ToList();
        if (q.Length == 0) return all;

        return all
            .Where(h => Normalize(h.Name).Contains(q)
                     || Normalize(h.NameEn).Contains(q)
                     || Normalize(h.Role).Contains(q))
            .OrderBy(h => Normalize(h.Name).StartsWith(q) || Normalize(h.NameEn).StartsWith(q) ? 0 : 1)
            .ThenBy(h => h.Name)
            .ToList();
    }

    public Hero? Find(string id) =>
        Data.Heroes.FirstOrDefault(h => string.Equals(h.Id, id, StringComparison.OrdinalIgnoreCase));

    public List<CounterView> GetCounters(Hero hero)
    {
        var result = new List<CounterView>();
        foreach (var id in hero.Counters)
        {
            var target = Find(id);
            if (target != null)
                result.Add(new CounterView { Hero = target, Reason = $"Роль: {target.Role}" });
        }
        return result;
    }

    // Возвращает личные сборки героя, а если их нет, то типовые сборки для его роли
    public (List<Build> Builds, bool IsGeneric) GetBuilds(Hero hero)
    {
        if (hero.Builds.Count > 0)
            return (hero.Builds, false);

        if (Data.RoleBuilds.TryGetValue(hero.Role, out var roleBuilds))
            return (roleBuilds, true);

        return (new List<Build>(), false);
    }
}
