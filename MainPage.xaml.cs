using System.Text.Json;
using System.Threading;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;
using MlbbHelper.Models;
using MlbbHelper.Services;

namespace MlbbHelper;

public partial class MainPage : ContentPage
{
    enum MainTab { Heroes, Builds, Favorites }

    static readonly (string Code, string Label)[] LaneFilters =
    {
        ("", "Все линии"),
        ("Exp", "Опыт"),
        ("Jungle", "Лес"),
        ("Mid", "Центр"),
        ("Gold", "Золото"),
        ("Roam", "Роум")
    };

    string _selectedLaneCode = "";
    MainTab _selectedTab;
    readonly HashSet<string> _favoriteIds = new(StringComparer.OrdinalIgnoreCase);
    readonly SemaphoreSlim _transitionLock = new(1, 1);
    CancellationTokenSource? _searchDebounce;
    bool _started;

    public MainPage()
    {
        InitializeComponent();
        foreach (var id in LoadFavorites())
            _favoriteIds.Add(id);
        CreateLaneFilters();
        UpdateTabStyles();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_started)
        {
            ApplyFilter();
            return;
        }

        _started = true;
        StatusLabel.Text = "Загружаем сохранённый справочник…";

        try
        {
            await DataService.Instance.LoadAsync();
            ApplyFilter();
            await CheckForUpdatesAsync();
        }
        catch
        {
            StatusLabel.Text = "Не удалось загрузить справочник. Попробуйте перезапустить приложение.";
        }
    }

    void CreateLaneFilters()
    {
        foreach (var lane in LaneFilters)
        {
            var button = new Button
            {
                Text = lane.Label,
                CommandParameter = lane.Code,
                Padding = new Thickness(13, 7),
                CornerRadius = 18,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                MinimumHeightRequest = 36,
                BorderWidth = 1
            };
            button.Clicked += OnLaneFilterTapped;
            LaneFilterLayout.Children.Add(button);
        }

        UpdateLaneFilterStyles();
    }

    void UpdateLaneFilterStyles()
    {
        foreach (var button in LaneFilterLayout.Children.OfType<Button>())
        {
            var selected = string.Equals(button.CommandParameter as string,
                _selectedLaneCode, StringComparison.OrdinalIgnoreCase);
            button.BackgroundColor = Color.FromArgb(selected ? "#315A9FD0" : "#8E16253B");
            button.BorderColor = Color.FromArgb(selected ? "#93D5FFFF" : "#386998C2");
            button.TextColor = Color.FromArgb(selected ? "#F0FAFF" : "#A8C4E0");
        }
    }

    void ApplyFilter()
    {
        var matches = DataService.Instance.Search(SearchEntry.Text ?? string.Empty, _selectedLaneCode);
        matches = _selectedTab switch
        {
            MainTab.Builds => matches.Where(hero => hero.Builds.Count > 0).ToList(),
            MainTab.Favorites => matches.Where(hero => _favoriteIds.Contains(hero.Id)).ToList(),
            _ => matches
        };

        foreach (var hero in matches)
            hero.IsFavorite = _favoriteIds.Contains(hero.Id);
        HeroList.ItemsSource = matches;

        var data = DataService.Instance.Data;
        PatchLabel.Text = string.IsNullOrWhiteSpace(data.Patch)
            ? "Справочник Mobile Legends: Bang Bang"
            : $"Актуальный патч · {data.Patch}";
        CountLabel.Text = HeroCount(matches.Count);
    }

    async Task SwitchTabAsync(MainTab next)
    {
        if (next == _selectedTab || !await _transitionLock.WaitAsync(0))
            return;

        try
        {
            var direction = (int)next > (int)_selectedTab ? 1 : -1;
            await HeroList.FadeToAsync(0, 100, Easing.CubicIn);
            _selectedTab = next;
            HeroList.TranslationX = 18 * direction;
            UpdateTabStyles();
            ApplyFilter();
            await Task.WhenAll(
                HeroList.FadeToAsync(1, 190, Easing.CubicOut),
                HeroList.TranslateToAsync(0, 0, 190, Easing.CubicOut));
        }
        finally
        {
            _transitionLock.Release();
        }
    }

    void UpdateTabStyles()
    {
        SetTabStyle(HeroesTabButton, _selectedTab == MainTab.Heroes);
        SetTabStyle(BuildsTabButton, _selectedTab == MainTab.Builds);
        SetTabStyle(FavoritesTabButton, _selectedTab == MainTab.Favorites);
    }

    static void SetTabStyle(Button button, bool selected)
    {
        button.TextColor = Color.FromArgb(selected ? "#70D9FF" : "#91A9C6");
        button.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
    }

    async void OnTabTapped(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string tab })
            return;

        await SwitchTabAsync(tab switch
        {
            "builds" => MainTab.Builds,
            "favorites" => MainTab.Favorites,
            _ => MainTab.Heroes
        });
    }

    void OnFavoriteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not Hero hero)
            return;

        if (!_favoriteIds.Add(hero.Id))
            _favoriteIds.Remove(hero.Id);
        hero.IsFavorite = _favoriteIds.Contains(hero.Id);
        Preferences.Set("favorite_hero_ids", JsonSerializer.Serialize(_favoriteIds));
        ApplyFilter();
    }

    static HashSet<string> LoadFavorites()
    {
        try
        {
            var ids = JsonSerializer.Deserialize<HashSet<string>>(Preferences.Get("favorite_hero_ids", "[]"));
            return new HashSet<string>(ids ?? new HashSet<string>(), StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    async Task CheckForUpdatesAsync()
    {
        StatusLabel.Text = "Проверяем обновления справочника…";
        var result = await DataService.Instance.UpdateCatalogAsync();
        ApplyFilter();

        StatusLabel.Text = result switch
        {
            UpdateResult.Updated => "Справочник обновлён и сохранён на устройстве.",
            UpdateResult.UpToDate => "Справочник актуален. Он доступен и без сети.",
            _ => "Нет подключения к сети. Используются сохранённые данные."
        };
    }

    async void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        _searchDebounce?.Cancel();
        _searchDebounce?.Dispose();
        var debounce = _searchDebounce = new CancellationTokenSource();
        try
        {
            await Task.Delay(140, debounce.Token);
            if (ReferenceEquals(_searchDebounce, debounce))
                ApplyFilter();
        }
        catch (OperationCanceledException)
        {
        }
    }

    void OnLaneFilterTapped(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string laneCode })
            return;

        _selectedLaneCode = laneCode;
        UpdateLaneFilterStyles();
        ApplyFilter();
    }

    async void OnRefreshing(object? sender, EventArgs e)
    {
        try
        {
            await CheckForUpdatesAsync();
        }
        finally
        {
            Refresh.IsRefreshing = false;
        }
    }

    async void OnHeroTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is Hero hero)
            await Navigation.PushAsync(new HeroPage(hero));
    }

    async void OnAboutTapped(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new AboutPage());
    }

    static string HeroCount(int count)
    {
        var lastTwo = count % 100;
        var last = count % 10;
        var noun = lastTwo is >= 11 and <= 14
            ? "героев"
            : last switch
            {
                1 => "герой",
                2 or 3 or 4 => "героя",
                _ => "героев"
            };
        return $"{count} {noun}";
    }
}
