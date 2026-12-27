# MLBB Helper

Android companion app for browsing MLBB heroes, ranked counters and ranked builds.

## Features

- Search the hero catalogue and filter by role.
- Save favorites on the device.
- Switch between Heroes, Builds and Favorites with a short fade and slide.
- Open a hero page and choose a rank tier for counters and builds.
- Cache the hero catalogue and hero statistics locally; the catalogue refreshes daily and per-hero meta refreshes after 24 hours, with manual refresh controls.
- Continue browsing cached results while offline.

## Data sources and accuracy

- Hero catalogue, roles and portrait URLs: [MLBBStats API](https://www.mlbbstats.com/en/api-docs). The catalogue source list includes the Mobile Legends Wiki and Liquipedia.
- Counters and ranked builds: [MLBB Dex API](https://mlbbdex.com/en/api-doc), which returns counter advantages and builds by lane and rank. Its site says the underlying wiki data is CC BY-SA and asks API users to credit the source.
- The app labels builds as ranked-statistics builds. The public endpoints used here do not identify a build with a named professional player or tournament match, so the app does not claim that these are personal pro-player builds. If a data provider exposes verifiable player/build attribution later, the model has a `PlayerName` field ready for it.
- API data can lag behind a live game patch. The patch value and local sync time are shown in the app; the hero page also shows the time that rank data was fetched.

## Build

Open `MlbbHelper.csproj` in Visual Studio with the .NET MAUI Android workload installed, or run:

```powershell
dotnet build MlbbHelper.csproj -f net8.0-android
```

## Transition demo

See [`docs/mlbb-helper-transition-demo.mp4`](docs/mlbb-helper-transition-demo.mp4) for a silent UI concept animation of the tab changes.
