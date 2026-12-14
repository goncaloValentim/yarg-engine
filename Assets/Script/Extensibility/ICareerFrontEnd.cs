namespace YARG.Extensibility
{
    /// <summary>
    /// Implemented by the front end, called by YARG. Only called for songs started through
    /// <see cref="ISessionHost.PlaySong"/>; songs started from YARG's own menus are not reported.
    /// </summary>
    public interface ICareerFrontEnd
    {
        /// <summary>The song finished loading and playback has started.</summary>
        void OnSongStarted(SongSessionInfo info);

        /// <summary>
        /// The song played to the end. YARG has already unloaded its gameplay scene.
        /// </summary>
        void OnSongEnded(SongResults results);

        /// <summary>
        /// The player quit the song from the pause or fail menu. YARG has already unloaded its
        /// gameplay scene.
        /// </summary>
        void OnSongQuit(SongSessionInfo info);

        /// <summary>
        /// Something went wrong before or during the song (for example the chart failed to load).
        /// </summary>
        void OnSongFailedToStart(PlayRequest request, string reason);
    }
}
