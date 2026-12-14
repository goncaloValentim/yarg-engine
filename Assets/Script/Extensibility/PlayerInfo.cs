using YARG.Core;

namespace YARG.Extensibility
{
    /// <summary>A player set up in YARG (a profile bound to a controller, or a bot).</summary>
    public readonly struct PlayerInfo
    {
        public PlayerInfo(int index, string name, bool isBot, Instrument instrument, Difficulty difficulty)
        {
            Index = index;
            Name = name;
            IsBot = isBot;
            Instrument = instrument;
            Difficulty = difficulty;
        }

        public int Index { get; }

        /// <summary>The YARG profile name.</summary>
        public string Name { get; }

        public bool IsBot { get; }

        /// <summary>Instrument currently selected for this player.</summary>
        public Instrument Instrument { get; }

        /// <summary>Difficulty currently selected for this player.</summary>
        public Difficulty Difficulty { get; }
    }
}
