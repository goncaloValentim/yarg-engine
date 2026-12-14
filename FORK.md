# About this fork

This repository is a modified version of [YARG](https://github.com/YARC-Official/YARG)
(Yet Another Rhythm Game). YARG and YARG.Core are licensed under the GNU Lesser General
Public License v3.0 or later; see [LICENSE](LICENSE). This fork, including every change
listed below, is distributed under the same license.

The fork exists so that a separate game can use YARG for chart playback and calibration
through a small, published hook API, while staying as close to upstream YARG as possible.

## Changes from upstream

Upstream base: `YARC-Official/YARG` branch `dev`, commit `0143e93` (14 Dec 2026).

| Date | Change |
| --- | --- |
| 2026-12-14 | YARG's game scripts (`Assets/Script`) compile into their own assembly, `YARG.Game`, instead of `Assembly-CSharp`. Third-party plugin scripts they depend on (`Assets/Plugins/Scripts`, DOTween modules, Discord Game SDK, Haukcode.sACN) got assembly definitions so `YARG.Game` can reference them. No code was changed. |
| 2026-12-14 | New `YARG.Extensibility` assembly (`Assets/Script/Extensibility`): a small hook API that lets an external front end start songs, open calibration, apply live tempo changes and receive results. YARG's side lives in `Assets/Script/Integration/FrontEnd`, plus four small hook calls in `GlobalVariables.cs`, `GameManager.cs` and `GameManager.Loading.cs`. Without a registered front end YARG behaves exactly as upstream. |
| 2026-12-14 | Compile fixes for the `YARG.Game` split, found in Unity 6000.3.5f2: sqlite-net (MIT) is vendored as source in `Assets/Plugins/Scripts/sqlite-net` instead of coming from NuGet, because NuGet's source files land in `Assembly-CSharp`, which `YARG.Game` cannot reference; `YARG.Game` references `UniTask.Linq`; `ThreadPoolKiller` uses `UnityEditor.Menu` explicitly. |

## Extensibility API

`YARG.Extensibility` contains only interfaces and plain data types (it references nothing but
YARG.Core), so a front end can be built against it without depending on the rest of YARG.

```csharp
using UnityEngine;
using YARG.Extensibility;

public sealed class MyFrontEnd : ICareerFrontEnd
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register() => Hooks.Register(new MyFrontEnd());

    public void Play(YARG.Core.Song.SongEntry song)
    {
        var request = new PlayRequest(song) { SongSpeed = 1f };
        request.Players.Add(new PlayerSetup(0, YARG.Core.Instrument.FiveFretGuitar, YARG.Core.Difficulty.Expert));
        Hooks.Host.PlaySong(request);
    }

    public void OnSongStarted(SongSessionInfo info) { }
    public void OnSongEnded(SongResults results) => Debug.Log($"Band score {results.BandScore}");
    public void OnSongQuit(SongSessionInfo info) { }
    public void OnSongFailedToStart(PlayRequest request, string reason) { }
}
```

| Member | What it does |
| --- | --- |
| `Hooks.Host.Library` | The scanned song library and a revision number that changes on rescan |
| `Hooks.Host.Players` | YARG's configured players (profile name, bot, current instrument and difficulty) |
| `Hooks.Host.PlaySong(request)` | Loads gameplay for a song with a starting speed and per-player instrument and difficulty. YARG's score screen is skipped; the front end gets `OnSongEnded`, `OnSongQuit` or `OnSongFailedToStart` after gameplay is unloaded |
| `Hooks.Host.Playback.SetSpeedMultiplier(x)` | Live tempo change relative to the starting speed, without restarting audio (tempo drift) |
| `Hooks.Host.OpenCalibration(onClosed)` | YARG's calibration scene; offsets stay in YARG's settings |
| `Hooks.Host.UnloadYargScene(onUnloaded)` | Unloads YARG's menu so the front end can show its own scenes |

Songs played at a speed other than 100% (including drift) are not saved to YARG's own score
history; the results passed to the front end are unaffected.

## Building

Build exactly as upstream YARG (see [README.md](README.md)). Desktop builds must keep the
**Mono** scripting backend so the LGPL assemblies (`YARG.Core.dll`, `YARG.Game.dll`) ship
as separate, replaceable DLLs.
