using System.Globalization;
using MlbbHelper.Models;
using MlbbHelper.Services;

namespace MlbbHelper;

public partial class HeroPage : ContentPage
{
    static readonly string[] RankKeys = ["all", "epic", "legend", "mythic", "honor", "glory"];
    static readonly string[] RankLabels = ["Все ранги", "Эпик", "Легенда", "Мифик", "Мифическая честь", "Мифическая слава"];
    readonly Hero _hero;
    bool _loaded;

    public HeroPage(Hero hero)
    {
        InitializeComponent();
        _hero = hero;
        BindingContext = hero;
        RankPicker.ItemsSource = RankLabels;
        RankPicker.SelectedIndex = 3;
        PatchLabel.Text = $"Патч {DataService.Instance.Data.Patch} · роли: {hero.Role}";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _loaded = true;
        await LoadMetaAsync();
    }

    async Task LoadMetaAsync(bool force = false)
    {
        var index = Math.Clamp(RankPicker.SelectedIndex, 0, RankKeys.Length - 1);
        var meta = await DataService.Instance.GetHeroMetaAsync(_hero, RankKeys[index], force);

        BindableLayout.SetItemsSource(CounterBox, meta.Counters);
        NoCountersLabel.IsVisible = meta.Counters.Count == 0;
        NoCountersLabel.Text = meta.Error ?? "Для выбранного ранга источник пока не вернул контрпики.";

        BindableLayout.SetItemsSource(GoodAgainstBox, meta.GoodAgainst);
        NoGoodAgainstLabel.IsVisible = meta.GoodAgainst.Count == 0;

        BindableLayout.SetItemsSource(BuildBox, meta.Builds);
        NoBuildsLabel.IsVisible = meta.Builds.Count == 0;
        NoBuildsLabel.Text = meta.Error ?? "Для выбранного ранга и линий сборки не найдены.";

        var timestamp = DateTimeOffset.TryParse(meta.Updated, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var updated)
            ? updated.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture)
            : "нет сохранённого времени";
        MetaStatusLabel.Text = meta.IsStale
            ? $"Офлайн · кэш от {timestamp}"
            : $"Обновлено: {timestamp} · ранг: {RankLabels[index]}";
        BuildNoteLabel.Text = meta.Error ??
            $"Сборки упорядочены по частоте выбора и win rate. Источник обновляется отдельно; запрос сделан {timestamp}.";
        BuildNoteLabel.IsVisible = true;
    }

    async void OnRankChanged(object? sender, EventArgs e)
    {
        if (_loaded) await LoadMetaAsync();
    }

    async void OnRefreshMetaClicked(object? sender, EventArgs e)
    {
        MetaStatusLabel.Text = "Обновляем статистику…";
        await LoadMetaAsync(force: true);
    }

    async void OnBackTapped(object? sender, TappedEventArgs e) => await Navigation.PopAsync();

    async void OnCounterTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject view && view.BindingContext is CounterView counter)
            await Navigation.PushAsync(new HeroPage(counter.Hero));
    }
}
