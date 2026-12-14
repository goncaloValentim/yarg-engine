using System.Collections.Generic;
using YARG.Core.Song;
using YARG.Extensibility;
using YARG.Song;

namespace YARG.Integration.FrontEnd
{
    /// <summary>Exposes <see cref="SongContainer"/> through <see cref="ISongLibrary"/>.</summary>
    internal sealed class SongLibrary : ISongLibrary
    {
        public IReadOnlyList<SongEntry> Songs => SongContainer.Songs ?? System.Array.Empty<SongEntry>();

        public int Revision => SongContainer.LibraryRevision;

        public bool IsReady => SongContainer.HasScanned && !SongContainer.IsRefreshing;
    }
}
