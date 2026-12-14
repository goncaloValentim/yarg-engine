namespace YARG.Extensibility
{
    /// <summary>Describes a song session started through <see cref="ISessionHost.PlaySong"/>.</summary>
    public sealed class SongSessionInfo
    {
        public SongSessionInfo(PlayRequest request, double songLength)
        {
            Request = request;
            SongLength = songLength;
        }

        /// <summary>The request that started the session, including its UserData.</summary>
        public PlayRequest Request { get; }

        /// <summary>Length of the song in seconds.</summary>
        public double SongLength { get; }
    }
}
