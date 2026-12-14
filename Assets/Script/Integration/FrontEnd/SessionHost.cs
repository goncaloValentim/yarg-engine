using System;
using System.Collections.Generic;
using UnityEngine;
using YARG.Extensibility;
using YARG.Player;

namespace YARG.Integration.FrontEnd
{
    /// <summary>
    /// YARG's implementation of <see cref="ISessionHost"/>. Installed into
    /// <see cref="Hooks.Host"/> before the first scene loads.
    /// </summary>
    internal sealed class SessionHost : ISessionHost
    {
        private readonly SongLibrary     _library  = new();
        private readonly PlaybackControl _playback = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            Hooks.Host = new SessionHost();
        }

        public ISongLibrary Library => _library;

        public IReadOnlyList<PlayerInfo> Players
        {
            get
            {
                var players = PlayerContainer.Players;
                var result = new PlayerInfo[players.Count];
                for (int i = 0; i < players.Count; i++)
                {
                    var profile = players[i].Profile;
                    result[i] = new PlayerInfo(i, profile.Name, profile.IsBot,
                        profile.CurrentInstrument, profile.CurrentDifficulty);
                }

                return result;
            }
        }

        public bool IsSongActive => FrontEndSession.IsSongActive;

        public IPlaybackControl Playback => FrontEndSession.ActiveGameManager != null ? _playback : null;

        public void PlaySong(PlayRequest request)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            EnsureIdle();

            var players = PlayerContainer.Players;
            foreach (var setup in request.Players)
            {
                if (setup.PlayerIndex < 0 || setup.PlayerIndex >= players.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(request),
                        $"Player index {setup.PlayerIndex} is out of range (there are {players.Count} players).");
                }

                if (!request.Song.HasInstrument(setup.Instrument))
                {
                    throw new ArgumentException(
                        $"The song '{request.Song.Name}' has no {setup.Instrument} part.", nameof(request));
                }
            }

            // Same state a song started from YARG's own menus gets, minus YARG's career context
            var state = PersistentState.Default;
            state.SetPlaybackSong(request.Song);
            state.SongSpeed = request.SongSpeed > 0f ? request.SongSpeed : 1f;
            GlobalVariables.State = state;

            foreach (var setup in request.Players)
            {
                var profile = players[setup.PlayerIndex].Profile;
                profile.CurrentInstrument = setup.Instrument;
                profile.CurrentDifficulty = setup.Difficulty;
            }

            FrontEndSession.BeginSong(request, state.SongSpeed);
            GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay);
        }

        public void OpenCalibration(Action onClosed)
        {
            EnsureIdle();

            FrontEndSession.BeginCalibration(onClosed);
            GlobalVariables.Instance.LoadScene(SceneIndex.Calibration);
        }

        public void UnloadYargScene(Action onUnloaded)
        {
            EnsureIdle();

            GlobalVariables.Instance.UnloadCurrentScene(onUnloaded);
        }

        private static void EnsureIdle()
        {
            if (FrontEndSession.IsSongActive)
            {
                throw new InvalidOperationException("A song started by the front end is still active.");
            }

            if (FrontEndSession.IsCalibrationActive)
            {
                throw new InvalidOperationException("Calibration opened by the front end is still showing.");
            }
        }
    }
}
