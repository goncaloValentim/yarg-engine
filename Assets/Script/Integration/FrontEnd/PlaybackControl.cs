using System;
using System.Collections.Generic;
using YARG.Core.Audio;
using YARG.Extensibility;
using YARG.Gameplay;
using YARG.Player;

namespace YARG.Integration.FrontEnd
{
    /// <summary>
    /// Live playback controls for the front end's song, wrapping <see cref="GameManager"/>.
    /// </summary>
    internal sealed class PlaybackControl : IPlaybackControl
    {
        // Keeps drift from ever reaching extreme speeds, whatever the front end asks for
        private const float MIN_MULTIPLIER = 0.5f;
        private const float MAX_MULTIPLIER = 2f;

        private static GameManager Current =>
            FrontEndSession.ActiveGameManager != null
                ? FrontEndSession.ActiveGameManager
                : throw new InvalidOperationException("No front-end song is playing.");

        public double SongTime => Current.SongTime;

        public double SongLength => Current.SongLength;

        public float CurrentSpeed => Current.SongSpeed;

        public void SetSpeedMultiplier(float multiplier)
        {
            var gameManager = Current;

            multiplier = Math.Clamp(multiplier, MIN_MULTIPLIER, MAX_MULTIPLIER);
            float target = FrontEndSession.BaseSongSpeed * multiplier;
            float delta = target - gameManager.SongSpeed;
            if (Math.Abs(delta) < 0.0001f)
            {
                return;
            }

            // In place: changes tempo without rebuilding playback, so audio and highway stay continuous
            gameManager.AdjustSongSpeedInPlace(delta);
        }

        private static readonly Dictionary<SongStem, double> _mutedStems = new();
        private static readonly HashSet<YargPlayer> _lockedPlayers = new();

        public bool SetStemMuted(SongStem stem, bool muted)
        {
            var gameManager = Current;
            if (!gameManager.HasStem(stem))
            {
                return false;
            }

            if (muted)
            {
                if (!_mutedStems.ContainsKey(stem))
                {
                    _mutedStems[stem] = GlobalAudioHandler.GetVolumeMultiplier(stem);
                    GlobalAudioHandler.SetVolumeMultiplier(stem, 0);
                }
            }
            else if (_mutedStems.Remove(stem, out double volume))
            {
                GlobalAudioHandler.SetVolumeMultiplier(stem, volume);
            }

            return true;
        }

        public void SetInputLocked(int playerIndex, bool locked)
        {
            _ = Current;
            var players = PlayerContainer.Players;
            if (playerIndex < 0 || playerIndex >= players.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(playerIndex));
            }

            var player = players[playerIndex];
            if (locked)
            {
                if (player.InputsEnabled && _lockedPlayers.Add(player))
                {
                    player.DisableInputs();
                }
            }
            else if (_lockedPlayers.Remove(player))
            {
                player.EnableInputs();
            }
        }

        /// <summary>Undoes every mute and input lock; called when the front end's song ends.</summary>
        internal static void RestoreAll()
        {
            foreach (var (stem, volume) in _mutedStems)
            {
                GlobalAudioHandler.SetVolumeMultiplier(stem, volume);
            }

            _mutedStems.Clear();

            foreach (var player in _lockedPlayers)
            {
                player.EnableInputs();
            }

            _lockedPlayers.Clear();
        }
    }
}
