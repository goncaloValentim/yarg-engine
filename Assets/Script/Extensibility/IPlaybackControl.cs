using YARG.Core.Audio;
namespace YARG.Extensibility
{
    /// <summary>
    /// Live controls for the song that is playing. Only valid between
    /// <see cref="ICareerFrontEnd.OnSongStarted"/> and the end of the song;
    /// get it fresh from <see cref="ISessionHost.Playback"/> each time.
    /// </summary>
    public interface IPlaybackControl
    {
        /// <summary>Current song time in seconds.</summary>
        double SongTime { get; }

        /// <summary>Length of the song in seconds.</summary>
        double SongLength { get; }

        /// <summary>The playback speed currently applied (1 = chart tempo).</summary>
        float CurrentSpeed { get; }

        /// <summary>
        /// Sets the playback speed relative to <see cref="PlayRequest.SongSpeed"/>, without
        /// restarting audio. Used for tempo drift: call it often with small changes
        /// (for example 0.98 to 1.02). All stems and the highway stay in sync.
        /// </summary>
        void SetSpeedMultiplier(float multiplier);

        /// <summary>
        /// Silences (or restores) one audio stem of the song, e.g. a guitar amp cutting out. Returns false
        /// when the song has no separate stem for it. Everything is restored when the song ends.
        /// </summary>
        bool SetStemMuted(SongStem stem, bool muted);

        /// <summary>
        /// Ignores (or restores) a player's controller input, e.g. while they swap a broken string. Notes
        /// that pass meanwhile are missed. Inputs are always restored when the song ends.
        /// </summary>
        void SetInputLocked(int playerIndex, bool locked);
    }
}
