using System;
using System.Collections.Generic;
using YARG.Core;

namespace YARG.Extensibility
{
    /// <summary>
    /// Implemented by YARG, called by the front end.
    /// </summary>
    public interface ISessionHost
    {
        /// <summary>The player's song library.</summary>
        ISongLibrary Library { get; }

        /// <summary>
        /// The players currently set up in YARG (profiles and controllers are managed by YARG).
        /// <see cref="PlayerSetup.PlayerIndex"/> indexes into this list.
        /// </summary>
        IReadOnlyList<PlayerInfo> Players { get; }

        /// <summary>True while a song started through <see cref="PlaySong"/> is loading or playing.</summary>
        bool IsSongActive { get; }

        /// <summary>
        /// Live controls for the song that is playing, or null when no song started through
        /// <see cref="PlaySong"/> is currently playing.
        /// </summary>
        IPlaybackControl Playback { get; }

        /// <summary>
        /// Loads YARG's gameplay scene and plays the requested song. When the song ends,
        /// YARG unloads gameplay and calls <see cref="ICareerFrontEnd.OnSongEnded"/> (or
        /// <see cref="ICareerFrontEnd.OnSongQuit"/> when the player quits) instead of showing
        /// its own score screen. The front end then shows its own scene.
        /// </summary>
        /// <exception cref="InvalidOperationException">A song or calibration is already active.</exception>
        void PlaySong(PlayRequest request);

        /// <summary>
        /// Opens YARG's calibration scene. Offsets are saved in YARG's own settings and used by
        /// gameplay automatically. <paramref name="onClosed"/> runs after the scene is unloaded.
        /// </summary>
        void OpenCalibration(Action onClosed);

        /// <summary>
        /// Unloads whatever YARG scene is loaded (menu, score screen...) so the front end can show
        /// its own scenes. <paramref name="onUnloaded"/> runs when done, or right away if nothing
        /// was loaded.
        /// </summary>
        void UnloadYargScene(Action onUnloaded);

        /// <summary>
        /// Opens YARG's settings menu on top of whatever is showing. Settings are saved by YARG when
        /// the menu closes; <paramref name="onClosed"/> runs after that.
        /// </summary>
        /// <exception cref="InvalidOperationException">A song or calibration is active.</exception>
        void OpenSettings(Action onClosed);

        /// <summary>
        /// Adds <paramref name="path"/> to YARG's song folders if it is not there yet, saves the settings
        /// and rescans the library. Does nothing if the folder is already configured.
        /// </summary>
        /// <exception cref="System.IO.DirectoryNotFoundException">The folder does not exist.</exception>
        void EnsureSongFolder(string path);

        /// <summary>
        /// Makes sure there is a player to play with: if no player is set up, connects (or creates) a
        /// profile named <paramref name="profileName"/> using the computer keyboard and YARG's default
        /// keyboard bindings. Any connected five-fret guitar controller is added to that player too (now and
        /// whenever one is plugged in later), with YARG's default bindings for it. Either way, player 0 is set to <paramref name="instrument"/> and
        /// <paramref name="difficulty"/>, and its info is returned.
        /// </summary>
        PlayerInfo EnsureKeyboardPlayer(string profileName, Instrument instrument, Difficulty difficulty);

        /// <summary>
        /// Makes the bot players match <paramref name="bandmates"/>: connects (or creates) one bot per
        /// bandmate with the given instrument and difficulty, and disconnects bots this method created
        /// earlier that are not in the list. Human players are untouched. Returns each bandmate's
        /// index into <see cref="Players"/>, in order.
        /// </summary>
        IReadOnlyList<int> SetBandmates(IReadOnlyList<BandmateSetup> bandmates);

        /// <summary>
        /// Raised for every menu input YARG receives (strum up/down, frets, start...), with true when it is a
        /// held-button repeat. Lets a front end drive its own menus with any controller YARG supports.
        /// </summary>
        event System.Action<MenuInput, bool> MenuInput;
    }
}
