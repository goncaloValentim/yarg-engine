using System;
using YARG.Extensibility;
using YARG.Gameplay;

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
    }
}
