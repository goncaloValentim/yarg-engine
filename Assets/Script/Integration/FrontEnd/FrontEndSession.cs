using System;
using System.Collections.Generic;
using System.Linq;
using YARG.Core.Logging;
using YARG.Extensibility;
using YARG.Gameplay;
using YARG.Gameplay.Player;
using YARG.Player;

namespace YARG.Integration.FrontEnd
{
    /// <summary>
    /// Tracks the song or calibration session that an external front end started through
    /// <see cref="ISessionHost"/>, and routes YARG's end-of-song and back-to-menu transitions
    /// back to that front end instead of YARG's own menus.
    /// </summary>
    /// <remarks>
    /// YARG code calls into this class from three places only: <see cref="NotifySongStarted"/>
    /// (gameplay started), <see cref="TryEndSong"/> (song finished, before the score screen) and
    /// <see cref="TryReturnToFrontEnd"/> (any request to go back to the main menu). When no front
    /// end started the session, every call is a no-op and YARG behaves exactly as upstream.
    /// </remarks>
    public static class FrontEndSession
    {
        private static PlayRequest     _request;
        private static SongSessionInfo _session;
        private static GameManager     _gameManager;
        private static Action          _calibrationClosed;

        /// <summary>True from <see cref="ISessionHost.PlaySong"/> until the song ends, is quit or fails.</summary>
        public static bool IsSongActive => _request is not null;

        /// <summary>True while calibration opened by a front end is showing.</summary>
        public static bool IsCalibrationActive => _calibrationClosed is not null;

        /// <summary>The starting speed of the session's song; drift multipliers are relative to it.</summary>
        internal static float BaseSongSpeed { get; private set; } = 1f;

        /// <summary>The gameplay manager of the session's song, once it has started.</summary>
        internal static GameManager ActiveGameManager =>
            _request is not null && _gameManager != null ? _gameManager : null;

        internal static void BeginSong(PlayRequest request, float baseSongSpeed)
        {
            _request = request;
            BaseSongSpeed = baseSongSpeed;
            _session = null;
            _gameManager = null;
        }

        internal static void BeginCalibration(Action onClosed)
        {
            _calibrationClosed = onClosed ?? (() => { });
        }

        /// <summary>
        /// Called by gameplay right after a player's engine is created: applies the front end's bot hit
        /// chance for that player, if any.
        /// </summary>
        public static void ApplyBotSkill(YargPlayer player, YARG.Core.Engine.BaseEngine engine)
        {
            if (_request is null || player is null || engine is null || !player.Profile.IsBot)
            {
                return;
            }

            int index = PlayerContainer.Players.ToList().IndexOf(player);
            foreach (var setup in _request.Players)
            {
                if (setup.PlayerIndex == index)
                {
                    engine.BotHitChance = setup.BotHitChance;
                    engine.BotSeed = unchecked(player.Profile.Name.GetHashCode() * 31 + _request.Song.Hash.GetHashCode());
                    return;
                }
            }
        }

        private static double _songLengthCap = -1;

        /// <summary>Called by gameplay loading: shortens the song if the front end asked for it.</summary>
        public static double CapSongLength(double songLength)
        {
            _songLengthCap = -1;
            if (_request is null || _request.MaxSongSeconds <= 0f || songLength <= _request.MaxSongSeconds)
            {
                return songLength;
            }

            _songLengthCap = _request.MaxSongSeconds;
            return _songLengthCap;
        }

        /// <summary>Called by the navigator for every menu input.</summary>
        public static void NotifyMenuInput(YARG.Core.Input.MenuAction action, bool repeat)
        {
            var input = action switch
            {
                YARG.Core.Input.MenuAction.Green  => MenuInput.Green,
                YARG.Core.Input.MenuAction.Red    => MenuInput.Red,
                YARG.Core.Input.MenuAction.Yellow => MenuInput.Yellow,
                YARG.Core.Input.MenuAction.Blue   => MenuInput.Blue,
                YARG.Core.Input.MenuAction.Orange => MenuInput.Orange,
                YARG.Core.Input.MenuAction.Up     => MenuInput.Up,
                YARG.Core.Input.MenuAction.Down   => MenuInput.Down,
                YARG.Core.Input.MenuAction.Left   => MenuInput.Left,
                YARG.Core.Input.MenuAction.Right  => MenuInput.Right,
                YARG.Core.Input.MenuAction.Start  => MenuInput.Start,
                YARG.Core.Input.MenuAction.Select => MenuInput.Select,
                _                                 => MenuInput.Other,
            };

            SessionHost.RaiseMenuInput(input, repeat);
        }

        /// <summary>Called by <see cref="GameManager"/> when playback starts.</summary>
        public static void NotifySongStarted(GameManager gameManager)
        {
            if (_request is null)
            {
                return;
            }

            _gameManager = gameManager;
            _session = new SongSessionInfo(_request, gameManager.SongLength);

            var session = _session;
            CallFrontEnd(frontEnd => frontEnd.OnSongStarted(session));
        }

        /// <summary>
        /// Called by <see cref="GameManager"/> when the song has played to the end and scores are
        /// recorded. Returns true when a front end owns the session; YARG then skips its score screen.
        /// </summary>
        public static bool TryEndSong(GameManager gameManager, int bandScore, int bandStars)
        {
            if (_request is null)
            {
                return false;
            }

            var session = _session ?? new SongSessionInfo(_request, gameManager.SongLength);
            var results = new SongResults(session, bandScore, bandStars, gameManager.SongSpeed,
                BuildPlayerResults(gameManager));

            // Stop gameplay updates so the end of the song isn't processed again while the scene unloads
            gameManager.enabled = false;

            EndSession();
            GlobalVariables.Instance.UnloadCurrentScene(
                () => CallFrontEnd(frontEnd => frontEnd.OnSongEnded(results)));
            return true;
        }

        /// <summary>
        /// Called by <see cref="GlobalVariables.LoadScene"/> before it loads YARG's main menu.
        /// Returns true when a front end owns the scene being left; the front end then gets
        /// control back and the menu is not loaded.
        /// </summary>
        public static bool TryReturnToFrontEnd(SceneIndex currentScene)
        {
            if (_request is not null && currentScene == SceneIndex.Gameplay)
            {
                var request = _request;
                var session = _session;

                EndSession();
                GlobalVariables.Instance.UnloadCurrentScene(() =>
                {
                    if (session is not null)
                    {
                        // Playback had started: the player quit from the pause or fail menu
                        CallFrontEnd(frontEnd => frontEnd.OnSongQuit(session));
                    }
                    else
                    {
                        // Gameplay bailed out while loading (YARG shows a toast with the details)
                        CallFrontEnd(frontEnd => frontEnd.OnSongFailedToStart(request,
                            "The song could not be loaded. See the YARG log for details."));
                    }
                });
                return true;
            }

            if (_calibrationClosed is not null && currentScene == SceneIndex.Calibration)
            {
                var onClosed = _calibrationClosed;
                _calibrationClosed = null;

                GlobalVariables.Instance.UnloadCurrentScene(() => Invoke(onClosed));
                return true;
            }

            // A front end that owns the main menu replaces YARG's menu everywhere
            if (Hooks.FrontEnd is ICareerMainMenu mainMenu)
            {
                GlobalVariables.Instance.UnloadCurrentScene(() => Invoke(mainMenu.ShowMainMenu));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Called by <see cref="GlobalVariables"/> at startup instead of loading YARG's menu. Returns
        /// true when a registered front end owns the main menu and was shown.
        /// </summary>
        public static bool TryShowFrontEndMainMenu()
        {
            if (Hooks.FrontEnd is not ICareerMainMenu mainMenu)
            {
                return false;
            }

            Invoke(mainMenu.ShowMainMenu);
            return true;
        }

        private static void EndSession()
        {
            PlaybackControl.RestoreAll();
            _request = null;
            _session = null;
            _gameManager = null;
            GlobalVariables.State = PersistentState.Default;
        }

        private static IReadOnlyList<PlayerResult> BuildPlayerResults(GameManager gameManager)
        {
            var yargPlayers = PlayerContainer.Players;
            return gameManager.Players
                .Where(player => !player.Player.IsReplay)
                .Select(player =>
                {
                    var profile = player.Player.Profile;
                    int index = -1;
                    for (int i = 0; i < yargPlayers.Count; i++)
                    {
                        if (ReferenceEquals(yargPlayers[i], player.Player))
                        {
                            index = i;
                            break;
                        }
                    }

                    int notesReached = _songLengthCap > 0 && player is TrackPlayer track
                        ? Math.Max(track.CountNotesUpTo(_songLengthCap), player.BaseStats.NotesHit)
                        : -1;

                    return new PlayerResult(index, profile.Name, profile.IsBot, profile.CurrentInstrument,
                        profile.CurrentDifficulty, player.BaseStats, player.BaseStats.GetAverageOffset(),
                        notesReached);
                })
                .ToArray();
        }

        private static void CallFrontEnd(Action<ICareerFrontEnd> call)
        {
            var frontEnd = Hooks.FrontEnd;
            if (frontEnd is null)
            {
                YargLogger.LogWarning("A front-end session ended but no front end is registered.");
                return;
            }

            try
            {
                call(frontEnd);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Front end threw an exception");
            }
        }

        private static void Invoke(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Front end threw an exception");
            }
        }
    }
}
