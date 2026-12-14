using YARG.Core;

namespace YARG.Extensibility
{
    /// <summary>A computer-played bandmate, set up as a YARG bot player.</summary>
    public readonly struct BandmateSetup
    {
        public BandmateSetup(string name, Instrument instrument, Difficulty difficulty)
        {
            Name = name;
            Instrument = instrument;
            Difficulty = difficulty;
        }

        /// <summary>Shown on the bandmate's highway. Also identifies their bot profile.</summary>
        public string Name { get; }

        public Instrument Instrument { get; }

        public Difficulty Difficulty { get; }
    }
}
