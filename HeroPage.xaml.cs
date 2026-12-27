using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MlbbHelper.Models;
using MlbbHelper.Services;

namespace MlbbHelper;

public partial class HeroPage : ContentPage
{
    static readonly string[] RankKeys = ["all", "epic", "legend", "mythic", "honor", "glory"];
    static readonly string[] RankLabels = ["Все ранги", "Эпик", "Легенда", "Мифик", "Мифическая честь", "Мифическая слава"];
    readonly Hero _hero;
    readonly SemaphoreSlim _sectionTransitionLock = new(1, 1);
    bool _checkedOnline;
    bool _rankReady;
    bool _showingBuilds;

    public HeroPage(Hero hero)
    {
        InitializeComponent();
        _hero = hero;
        BindingContext = hero;
        RankPicker.ItemsSource = RankLabels;
        RankPicker.SelectedIndex = 0;
        _rankReady = true;
        UpdateSectionStyles();
        ShowDetails();
        UpdateStatusLabel.Text = "Показываем сохранённые данные…";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_checkedOnline)
            return;
        _checkedOnline = true;
        await RefreshSelectedRankAsync();
    }

    async void OnRankChanged(object? sender, EventArgs e)
    {
        if (_rankReady)
            await RefreshSelectedRankAsync();
    }

    async Task RefreshSelectedRankAsync()
    {
        var index = Math.Clamp(RankPicker.SelectedIndex, 0, RankKeys.Length - 1);
        UpdateStatusLabel.Text = $"Проверяем контрпики и сборки: {RankLabels[index]}…";
        try
        {
            var updated = await DataService.Instance.RefreshHeroDetailsAsync(_hero, RankKeys[index]);
            ShowDetails();
            UpdateStatusLabel.Text = updated
                ? $"Статистика ранга «{RankLabels[index]}» обновлена."
                : "Показан кэш сохранённых данных.";
        }
        catch
        {
            UpdateStatusLabel.Text = "Не удалось обновить профиль. Показаны сохранённые данные.";
        }
    }

    void ShowDetails()
    {
        var service = DataService.Instance;
        var rank = RankKeys[Math.Clamp(RankPicker.SelectedIndex, 0, RankKeys.Length - 1)];
        var counters = service.GetCounters(_hero, rank);
        var goodAgainst = service.GetGoodAgainst(_hero, rank);
        var builds = service.GetBuilds(_hero, rank);

        NoCountersLabel.IsVisible = counters.Count == 0;
        NoGoodAgainstLabel.IsVisible = goodAgainst.Count == 0;
        NoBuildsLabel.IsVisible = builds.Count == 0;

        if (_showingBuilds)
            BindBuilds(service, rank);
        else
            BindCounters(counters, goodAgainst);

        if (builds.Count > 0)
        {
            var rankDescription = builds[0].Rank.Equals("all", StringComparison.OrdinalIgnoreCase)
                ? "всех рангов"
                : $"ранга «{GameLocalization.RankName(builds[0].Rank)}»";
            BuildNoteLabel.Text = $"Варианты для {rankDescription}. Первые 3 предмета — статистическое ядро, ещё 3 — подходящее по линии дополнение. Это полная рекомендуемая сборка, не запись конкретного игрока.";
        }
        else
        {
            BuildNoteLabel.Text = "Популярные варианты по игровой статистике.";
        }

        PatchLabel.Text = string.IsNullOrWhiteSpace(service.Data.Patch)
            ? "Данные сообщества MLBB"
            : $"Данные сообщества MLBB · патч {service.Data.Patch}";
    }

    void BindCounters(List<CounterView> counters, List<CounterView> goodAgainst)
    {
        BindableLayout.SetItemsSource(CounterBox, counters);
        BindableLayout.SetItemsSource(GoodAgainstBox, goodAgainst);
    }

    void BindBuilds(DataService service, string rank)
    {
        BindableLayout.SetItemsSource(BuildBox, service.GetBuildCards(_hero, rank));
    }

    void UpdateSectionStyles()
    {
        SetTabStyle(CounterTabButton, !_showingBuilds);
        SetTabStyle(BuildTabButton, _showingBuilds);
    }

    static void SetTabStyle(Button button, bool isSelected)
    {
        button.BackgroundColor = Color.FromArgb(isSelected ? "#315A9FD0" : "#8E16253B");
        button.BorderColor = Color.FromArgb(isSelected ? "#93D5FFFF" : "#386998C2");
        button.TextColor = Color.FromArgb(isSelected ? "#F0FAFF" : "#A8C4E0");
    }

    async void OnSectionTapped(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string section })
            return;

        var showBuilds = section == "builds";
        if (showBuilds == _showingBuilds || !await _sectionTransitionLock.WaitAsync(0))
            return;

        try
        {
            var current = _showingBuilds ? BuildSection : CounterSection;
            var next = showBuilds ? BuildSection : CounterSection;
            var service = DataService.Instance;
            var rank = RankKeys[Math.Clamp(RankPicker.SelectedIndex, 0, RankKeys.Length - 1)];
            if (showBuilds)
                BindBuilds(service, rank);
            else
                BindCounters(service.GetCounters(_hero, rank), service.GetGoodAgainst(_hero, rank));
            await current.FadeToAsync(0, 90, Easing.CubicIn);
            current.IsVisible = false;
            next.Opacity = 0;
            next.TranslationX = showBuilds ? 14 : -14;
            next.IsVisible = true;
            _showingBuilds = showBuilds;
            UpdateSectionStyles();
            await Task.WhenAll(
                next.FadeToAsync(1, 180, Easing.CubicOut),
                next.TranslateToAsync(0, 0, 180, Easing.CubicOut));
            await PageScroll.ScrollToAsync(0, 0, true);
        }
        finally
        {
            _sectionTransitionLock.Release();
        }
    }

    async void OnBackTapped(object? sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    async void OnCounterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is CounterView counter)
            await Navigation.PushAsync(new HeroPage(counter.Hero));
    }
}
