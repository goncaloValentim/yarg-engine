using System.Collections.Generic;
using YARG.Core;
using YARG.Core.Engine;

namespace YARG.Extensibility
{
    /// <summary>Results of a song that was played to the end.</summary>
    public sealed class SongResults
    {
        public SongResults(SongSessionInfo session, int bandScore, int bandStars,
            float finalSongSpeed, IReadOnlyList<PlayerResult> players)
        {
            Session = session;
            BandScore = bandScore;
            BandStars = bandStars;
            FinalSongSpeed = finalSongSpeed;
            Players = players;
        }

        public SongSessionInfo Session { get; }

        public int BandScore { get; }

        /// <summary>Band stars, 0 to 6 (6 = gold stars).</summary>
        public int BandStars { get; }

        /// <summary>Playback speed at the end of the song, including drift.</summary>
        public float FinalSongSpeed { get; }

        public IReadOnlyList<PlayerResult> Players { get; }
    }

    /// <summary>Results for one player.</summary>
    public sealed class PlayerResult
    {
        public PlayerResult(int playerIndex, string name, bool isBot, Instrument instrument,
            Difficulty difficulty, BaseStats stats, double averageOffset, int notesReached = -1)
        {
            _notesReached = notesReached;
            PlayerIndex = playerIndex;
            Name = name;
            IsBot = isBot;
            Instrument = instrument;
            Difficulty = difficulty;
            Stats = stats;
            AverageOffset = averageOffset;
        }

        /// <summary>Index into <see cref="ISessionHost.Players"/> at the time the song started.</summary>
        public int PlayerIndex { get; }

        public string Name { get; }

        public bool IsBot { get; }

        public Instrument Instrument { get; }

        public Difficulty Difficulty { get; }

        /// <summary>YARG's full engine statistics (score, combo, notes hit, star power...).</summary>
        public BaseStats Stats { get; }

        public int Score => Stats.TotalScore;

        public float Stars => Stats.Stars;

        public int NotesHit => Stats.NotesHit;

        private readonly int _notesReached;

        /// <summary>
        /// Notes in the part of the song that was played: all of them normally, fewer when the song was
        /// cut short with <see cref="PlayRequest.MaxSongSeconds"/>.
        /// </summary>
        public int TotalNotes => _notesReached >= 0 ? _notesReached : Stats.TotalNotes;

        public int MaxCombo => Stats.MaxCombo;

        public float Accuracy => Stats.Percent;

        /// <summary>Average hit offset in seconds (negative = early).</summary>
        public double AverageOffset { get; }
    }
}
