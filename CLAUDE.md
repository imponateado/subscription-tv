# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Plays recent videos from the user's YouTube subscriptions back to back. No login or API key: channels come from a Google Takeout `subscriptions.csv` (personal, gitignored) and videos from each channel's public RSS feed. .NET 10, Blazor Server, shipped as one self-contained binary.

## Commands

There is no solution file, so always name the project. From the repo root:

```sh
dotnet run --project SubscriptionTv                        # http://localhost:3000, reads ./subscriptions.csv
dotnet test SubscriptionTv.Tests                           # all tests
dotnet test SubscriptionTv.Tests --filter FeedRss          # one test
dotnet publish SubscriptionTv -c Release -o publish        # single binary: publish/SubscriptionTv [csv path]
```

- `dotnet run` executes with `SubscriptionTv/` as working directory, so a CSV path passed after `--` is relative to that folder, not the repo root. The default comes from `launchSettings.json`.
- Port 3000 is hardcoded in `Program.cs`; startup crashes if another instance is already running.

## Architecture

- `Program.cs` parses the CSV once at startup and registers a singleton `Feeds`. A changed CSV needs a restart.
- `Feeds.cs` holds all the non-UI logic: CSV parsing, RSS parsing, and the parallel fetch. A channel that fails (404, timeout, bad XML) is logged and skipped, never fatal to the load.
- `Home.razor` owns the queue and the current video, all server-side in the Blazor circuit. There is no HTTP API and nothing is persisted. Prerendering is off, and the disconnected-circuit retention is 12h so a phone with its screen off keeps its queue.
- `wwwroot/player.js` wraps the YouTube IFrame API. The loop between the two: `OnAfterRenderAsync` calls `show()` when the current video id changes; the player calls back `Step(1)` (`[JSInvokable]`) when a video ends or errors, which advances the queue.

Things that are easy to break:

- `YT.Player` replaces the element it is given with an iframe, so `show()` gives it a child of the Blazor-managed div, never the div itself.
- The player is created asynchronously, so `show()` can be called before `onReady`; `wantedId` covers that gap.
- The content root is the executable's folder, not the working directory. The `BundleWwwroot` target in `SubscriptionTv.csproj` puts `wwwroot` and the static assets manifest inside the single binary, which the SDK does not do. After touching either, copy only the published binary to an empty folder and check that `/` and `/player.js` load.

## Known limits

- YouTube's RSS returns only the 15 latest uploads per channel, so long periods are incomplete for very active channels.
- The server listens on `0.0.0.0` with no authentication, on purpose, so it can be opened from a phone on the same network.

## Conventions

UI text, log messages, comments and test names are in Brazilian Portuguese; other identifiers are in English.
