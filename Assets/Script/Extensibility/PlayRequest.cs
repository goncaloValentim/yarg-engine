using System;
using System.Collections.Generic;
using YARG.Core;
using YARG.Core.Song;

namespace YARG.Extensibility
{
    /// <summary>
    /// What to play. Built by the front end and passed to <see cref="ISessionHost.PlaySong"/>.
    /// </summary>
    public sealed class PlayRequest
    {
        public PlayRequest(SongEntry song)
        {
            Song = song ?? throw new ArgumentNullException(nameof(song));
        }

        /// <summary>The song to play, from <see cref="ISongLibrary.Songs"/>.</summary>
        public SongEntry Song { get; }

        /// <summary>
        /// Starting playback speed (1 = chart tempo). Live tempo drift is applied on top of it
        /// with <see cref="IPlaybackControl.SetSpeedMultiplier"/>.
        /// </summary>
        public float SongSpeed { get; set; } = 1f;

        /// <summary>
        /// Instrument and difficulty per player. Players not listed keep what they have selected
        /// in YARG. Leave empty to use YARG's current selections for everyone.
        /// </summary>
        public IList<PlayerSetup> Players { get; } = new List<PlayerSetup>();

        /// <summary>
        /// Opaque value owned by the front end (for example a gig and setlist position).
        /// YARG never reads it; it is handed back in <see cref="SongSessionInfo"/>.
        /// </summary>
        public object UserData { get; set; }

        /// <summary>
        /// For testing: when above 0, the song ends after this many seconds and results only count the
        /// notes reached by then.
        /// </summary>
        public float MaxSongSeconds { get; set; }
    }

    /// <summary>Instrument and difficulty for one YARG player.</summary>
    public readonly struct PlayerSetup
    {
        public PlayerSetup(int playerIndex, Instrument instrument, Difficulty difficulty, float botHitChance = 1f)
        {
            PlayerIndex = playerIndex;
            Instrument = instrument;
            Difficulty = difficulty;
            BotHitChance = botHitChance;
        }

        /// <summary>Index into <see cref="ISessionHost.Players"/>.</summary>
        public int PlayerIndex { get; }

        public Instrument Instrument { get; }

        public Difficulty Difficulty { get; }

        /// <summary>
        /// For bot players only: chance (0..1) of hitting each note. 1 is a perfect bot. Supported on
        /// five-fret guitar and bass, four- and five-lane drums and five-lane keys.
        /// </summary>
        public float BotHitChance { get; }
    }
}
