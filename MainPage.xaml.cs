using System.Collections.ObjectModel;
using System.Text.Json;
using MlbbHelper.Models;
using MlbbHelper.Services;

namespace MlbbHelper;

public partial class MainPage : ContentPage
{
    enum AppTab { Heroes, Builds, Favorites }

    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    readonly ObservableCollection<Hero> _items = new();
    readonly SemaphoreSlim _transitionLock = new(1, 1);
    AppTab _selectedTab;
    string _roleFilter = "Все";
    HashSet<string> _favorites = new(StringComparer.OrdinalIgnoreCase);
    bool _started;

    public MainPage()
    {
        InitializeComponent();
        _favorites = LoadFavorites();
        TabContent.Content = CreateHeroList();
        ApplyFilter();
        UpdateTabStyles();
        UpdateRoleFilterStyles();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_started) return;
        _started = true;

        try
        {
            await DataService.Instance.LoadAsync();
            ApplyFilter();
            PatchLabel.Text = DataService.Instance.Data.Heroes.Count == 0
                ? "Нет данных героев · проверьте соединение"
                : $"Патч {DataService.Instance.Data.Patch}  •  героев: {DataService.Instance.Data.Heroes.Count}";
            await RefreshDataAsync();
        }
        catch
        {
            PatchLabel.Text = "Не удалось загрузить локальные данные";
        }
    }

    async Task RefreshDataAsync(bool force = false)
    {
        try
        {
            var result = await DataService.Instance.UpdateAsync(force);
            if (result == UpdateResult.Updated)
            {
                PatchLabel.Text = $"Патч {DataService.Instance.Data.Patch}  •  данные обновлены";
                ApplyFilter();
            }
            else if (result == UpdateResult.Offline && DataService.Instance.Data.Heroes.Count > 0)
            {
                PatchLabel.Text = $"Патч {DataService.Instance.Data.Patch}  •  офлайн данные";
            }

        }
        catch
        {
            // Локальные данные остаются доступными без сети.
        }
    }

    CollectionView CreateHeroList()
    {
        var view = new CollectionView
        {
            ItemsSource = _items,
            SelectionMode = SelectionMode.None,
            ItemSizingStrategy = ItemSizingStrategy.MeasureAllItems,
            ItemsLayout = new GridItemsLayout(ItemsLayoutOrientation.Vertical, 2)
            {
                HorizontalItemSpacing = 10,
                VerticalItemSpacing = 10
            },
            EmptyView = new Label
            {
                Text = "Здесь пока пусто. Попробуйте другой фильтр или обновите данные.",
                TextColor = Color.FromArgb("#9BB8D9"),
                FontSize = 14,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(22, 38)
            }
        };

        view.ItemTemplate = new DataTemplate(() =>
        {
            var portrait = new Grid { HeightRequest = 112 };
            var initial = new Label
            {
                FontSize = 40,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#BFE8FF"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            initial.SetBinding(Label.TextProperty, nameof(Hero.Initial));

            var image = new Image { Aspect = Aspect.AspectFill };
            image.SetBinding(Image.SourceProperty, nameof(Hero.ImageUrl));
            portrait.Children.Add(initial);
            portrait.Children.Add(image);

            var portraitFrame = new Border
            {
                Stroke = Color.FromArgb("#4775A8"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(17) },
                BackgroundColor = Color.FromArgb("#17315A"),
                Content = portrait
            };

            var name = new Label { FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#F0F6FF"), LineBreakMode = LineBreakMode.TailTruncation };
            name.SetBinding(Label.TextProperty, nameof(Hero.Name));
            var role = new Label { FontSize = 11, TextColor = Color.FromArgb("#8DBCEB"), LineBreakMode = LineBreakMode.TailTruncation };
            role.SetBinding(Label.TextProperty, nameof(Hero.Role));
            var buildInfo = new Label { FontSize = 10, TextColor = Color.FromArgb("#67C9F0"), IsVisible = _selectedTab == AppTab.Builds };
            buildInfo.SetBinding(Label.TextProperty, new Binding(nameof(Hero.Builds), converter: BuildSummaryConverter.Instance));

            var favorite = new Button
            {
                Text = "☆",
                FontSize = 20,
                TextColor = Color.FromArgb("#FFD36E"),
                BackgroundColor = Color.FromArgb("#182947"),
                Padding = new Thickness(0),
                WidthRequest = 38,
                HeightRequest = 38,
                CornerRadius = 19,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start
            };
            favorite.SetBinding(Button.TextProperty, new Binding(nameof(Hero.Id), converter: new FavoriteGlyphConverter(_favorites)));
            favorite.Clicked += OnFavoriteClicked;

            var overlay = new Grid { Padding = 8, Children = { favorite } };
            var cardContent = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }, RowSpacing = 9 };
            cardContent.Add(new Grid { Children = { portraitFrame, overlay } }, 0, 0);
            cardContent.Add(new VerticalStackLayout { Spacing = 2, Children = { name, role, buildInfo } }, 0, 1);

            var card = new Border
            {
                Stroke = Color.FromArgb("#29466F"),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(20) },
                Background = Color.FromArgb("#162747"),
                Padding = new Thickness(10),
                Content = cardContent
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += OnHeroTapped;
            card.GestureRecognizers.Add(tap);
            return card;
        });

        return view;
    }

    void ApplyFilter()
    {
        if (_items is null) return;
        var heroes = DataService.Instance.Search(SearchEntry.Text ?? "");
        if (_roleFilter != "Все")
            heroes = heroes.Where(h => RoleMatches(h.Role, _roleFilter)).ToList();

        heroes = _selectedTab switch
        {
            // Ranked build data is fetched on demand from the hero detail screen.
            AppTab.Builds => heroes,
            AppTab.Favorites => heroes.Where(h => _favorites.Contains(h.Id)).ToList(),
            _ => heroes
        };

        _items.Clear();
        foreach (var hero in heroes) _items.Add(hero);
    }

    static bool RoleMatches(string role, string filter)
    {
        var value = role.Trim().ToLowerInvariant();
        return filter switch
        {
            "Танк" => value.Contains("tank") || value.Contains("танк"),
            "Боец" => value.Contains("fighter") || value.Contains("боец"),
            "Убийца" => value.Contains("assassin") || value.Contains("убийц"),
            "Маг" => value.Contains("mage") || value.Contains("маг"),
            "Стрелок" => value.Contains("marksman") || value.Contains("стрел"),
            "Поддержка" => value.Contains("support") || value.Contains("поддерж"),
            _ => true
        };
    }

    async Task SwitchTabAsync(AppTab next)
    {
        if (next == _selectedTab || !await _transitionLock.WaitAsync(0)) return;
        try
        {
            var direction = (int)next > (int)_selectedTab ? 1 : -1;
            await TabContent.FadeTo(0, 90, Easing.CubicIn);
            _selectedTab = next;
            TabContent.Content = CreateHeroList();
            TabContent.TranslationX = 18 * direction;
            UpdateTabStyles();
            ApplyFilter();
            await Task.WhenAll(
                TabContent.FadeTo(1, 190, Easing.CubicOut),
                TabContent.TranslateTo(0, 0, 190, Easing.CubicOut));
        }
        finally
        {
            _transitionLock.Release();
        }
    }

    void UpdateTabStyles()
    {
        PageTitle.Text = _selectedTab switch
        {
            AppTab.Builds => "Сборки",
            AppTab.Favorites => "Избранное",
            _ => "Герои"
        };
        HeroesTab.TextColor = _selectedTab == AppTab.Heroes ? Color.FromArgb("#6ED5FF") : Color.FromArgb("#8FA9CA");
        BuildsTab.TextColor = _selectedTab == AppTab.Builds ? Color.FromArgb("#6ED5FF") : Color.FromArgb("#8FA9CA");
        FavoritesTab.TextColor = _selectedTab == AppTab.Favorites ? Color.FromArgb("#6ED5FF") : Color.FromArgb("#8FA9CA");
        HeroesTab.FontAttributes = _selectedTab == AppTab.Heroes ? FontAttributes.Bold : FontAttributes.None;
        BuildsTab.FontAttributes = _selectedTab == AppTab.Builds ? FontAttributes.Bold : FontAttributes.None;
        FavoritesTab.FontAttributes = _selectedTab == AppTab.Favorites ? FontAttributes.Bold : FontAttributes.None;
    }

    async void OnTabClicked(object? sender, EventArgs e)
    {
        if (sender == BuildsTab) await SwitchTabAsync(AppTab.Builds);
        else if (sender == FavoritesTab) await SwitchTabAsync(AppTab.Favorites);
        else await SwitchTabAsync(AppTab.Heroes);
    }

    async void OnRefreshTapped(object? sender, TappedEventArgs e)
    {
        PatchLabel.Text = "Обновляем каталог…";
        await Task.WhenAll(RefreshDataAsync(force: true), RefreshGlyph.RotateTo(360, 550, Easing.CubicInOut));
        RefreshGlyph.Rotation = 0;
        if (DataService.Instance.Data.Heroes.Count == 0)
            PatchLabel.Text = "Нет соединения · локальные данные недоступны";
    }

    void OnRoleFilterClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button) return;
        _roleFilter = button.Text;
        UpdateRoleFilterStyles();
        ApplyFilter();
    }

    void UpdateRoleFilterStyles()
    {
        foreach (var child in RoleFilters.Children.OfType<Button>())
        {
            var active = child.Text == _roleFilter;
            child.BackgroundColor = active ? Color.FromArgb("#4AC4F2") : Color.FromArgb("#172B4C");
            child.TextColor = active ? Color.FromArgb("#07111F") : Color.FromArgb("#A9C3E2");
        }
    }

    void OnSearchChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    void OnFavoriteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.BindingContext is not Hero hero) return;
        if (!_favorites.Add(hero.Id)) _favorites.Remove(hero.Id);
        SaveFavorites();
        ApplyFilter();
    }

    async void OnHeroTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject view && view.BindingContext is Hero hero)
            await Navigation.PushAsync(new HeroPage(hero));
    }

    HashSet<string> LoadFavorites()
    {
        try
        {
            var stored = Preferences.Get("favorite_hero_ids", "[]");
            return JsonSerializer.Deserialize<HashSet<string>>(stored, JsonOptions) ?? new(StringComparer.OrdinalIgnoreCase);
        }
        catch { return new(StringComparer.OrdinalIgnoreCase); }
    }

    void SaveFavorites() => Preferences.Set("favorite_hero_ids", JsonSerializer.Serialize(_favorites, JsonOptions));

    sealed class FavoriteGlyphConverter(HashSet<string> favorites) : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            value is string id && favorites.Contains(id) ? "★" : "☆";
        public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    sealed class BuildSummaryConverter : IValueConverter
    {
        public static BuildSummaryConverter Instance { get; } = new();
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            value is IEnumerable<Build> builds && builds.Any() ? $"{builds.Count()} сборок" : "Открыть актуальные сборки";
        public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }
}
