using System.Collections.Generic;
using YARG.Core.Song;

namespace YARG.Extensibility
{
    /// <summary>
    /// Read-only view of YARG's scanned song library.
    /// </summary>
    public interface ISongLibrary
    {
        /// <summary>All songs found in the player's song folders.</summary>
        IReadOnlyList<SongEntry> Songs { get; }

        /// <summary>
        /// Increases every time the library is rescanned. Compare with a stored value to know
        /// whether cached setlists need rebuilding.
        /// </summary>
        int Revision { get; }

        /// <summary>False until YARG's first scan has finished, and while a rescan is running.</summary>
        bool IsReady { get; }
    }
}
