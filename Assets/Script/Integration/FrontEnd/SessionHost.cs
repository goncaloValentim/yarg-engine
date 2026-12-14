using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using YARG.Core;
using YARG.Core.Game;
using YARG.Core.Logging;
using YARG.Extensibility;
using YARG.Menu.Settings;
using YARG.Player;
using YARG.Settings;
using YARG.Song;

namespace YARG.Integration.FrontEnd
{
    /// <summary>
    /// YARG's implementation of <see cref="ISessionHost"/>. Installed into
    /// <see cref="Hooks.Host"/> before the first scene loads.
    /// </summary>
    internal sealed class SessionHost : ISessionHost
    {
        private readonly SongLibrary     _library  = new();
        private readonly PlaybackControl _playback = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            Hooks.Host = new SessionHost();
        }

        public ISongLibrary Library => _library;

        public IReadOnlyList<PlayerInfo> Players
        {
            get
            {
                var players = PlayerContainer.Players;
                var result = new PlayerInfo[players.Count];
                for (int i = 0; i < players.Count; i++)
                {
                    var profile = players[i].Profile;
                    result[i] = new PlayerInfo(i, profile.Name, profile.IsBot,
                        profile.CurrentInstrument, profile.CurrentDifficulty);
                }

                return result;
            }
        }

        public bool IsSongActive => FrontEndSession.IsSongActive;

        public IPlaybackControl Playback => FrontEndSession.ActiveGameManager != null ? _playback : null;

        public void PlaySong(PlayRequest request)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            EnsureIdle();

            var players = PlayerContainer.Players;
            foreach (var setup in request.Players)
            {
                if (setup.PlayerIndex < 0 || setup.PlayerIndex >= players.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(request),
                        $"Player index {setup.PlayerIndex} is out of range (there are {players.Count} players).");
                }

                if (!request.Song.HasInstrument(setup.Instrument))
                {
                    throw new ArgumentException(
                        $"The song '{request.Song.Name}' has no {setup.Instrument} part.", nameof(request));
                }
            }

            // Same state a song started from YARG's own menus gets, minus YARG's career context
            var state = PersistentState.Default;
            state.SetPlaybackSong(request.Song);
            state.SongSpeed = request.SongSpeed > 0f ? request.SongSpeed : 1f;
            GlobalVariables.State = state;

            foreach (var setup in request.Players)
            {
                var profile = players[setup.PlayerIndex].Profile;
                profile.CurrentInstrument = setup.Instrument;
                profile.CurrentDifficulty = setup.Difficulty;
            }

            FrontEndSession.BeginSong(request, state.SongSpeed);
            GlobalVariables.Instance.LoadScene(SceneIndex.Gameplay);
        }

        public void OpenCalibration(Action onClosed)
        {
            EnsureIdle();

            FrontEndSession.BeginCalibration(onClosed);
            GlobalVariables.Instance.LoadScene(SceneIndex.Calibration);
        }

        public void UnloadYargScene(Action onUnloaded)
        {
            EnsureIdle();

            GlobalVariables.Instance.UnloadCurrentScene(onUnloaded);
        }

        public void OpenSettings(Action onClosed)
        {
            EnsureIdle();

            var menu = SettingsMenu.Instance;
            if (menu == null)
            {
                throw new InvalidOperationException("YARG's settings menu is not loaded.");
            }

            void OnOpenStateChanged(bool open)
            {
                if (open)
                {
                    return;
                }

                SettingsMenu.OpenStateChanged -= OnOpenStateChanged;
                try
                {
                    onClosed?.Invoke();
                }
                catch (Exception e)
                {
                    YargLogger.LogException(e, "Front end threw an exception");
                }
            }

            SettingsMenu.OpenStateChanged += OnOpenStateChanged;
            menu.gameObject.SetActive(true);
        }

        public void EnsureSongFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("No folder given.", nameof(path));
            }

            string fullPath = Path.GetFullPath(path);
            if (!Directory.Exists(fullPath))
            {
                throw new DirectoryNotFoundException($"Song folder '{fullPath}' does not exist.");
            }

            var folders = SettingsManager.Settings.SongFolders;
            if (folders.Any(f => !string.IsNullOrWhiteSpace(f) &&
                    string.Equals(Path.GetFullPath(f).TrimEnd(Path.DirectorySeparatorChar),
                        fullPath.TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal)))
            {
                return;
            }

            folders.Add(fullPath);
            SettingsManager.SaveSettings();
            YargLogger.LogFormatInfo("Front end added song folder {0}, rescanning", fullPath);

            // Full scan so the new folder is read (quick scans only read the cache)
            SongContainer.RunRefresh(false).Forget();
        }

        public PlayerInfo EnsureKeyboardPlayer(string profileName, Instrument instrument, Difficulty difficulty)
        {
            if (PlayerContainer.Players.Count == 0)
            {
                var profile = PlayerContainer.Profiles.FirstOrDefault(p => !p.IsBot && p.Name == profileName);
                if (profile == null)
                {
                    profile = new YargProfile
                    {
                        Name = PlayerContainer.GetUniqueProfileName(profileName),
                        NoteSpeed = 5,
                        HighwayLength = 1,
                        GameMode = instrument.ToNativeGameMode(),
                    };
                    PlayerContainer.AddProfile(profile);
                }

                var player = PlayerContainer.CreatePlayerFromProfile(profile, true);
                if (player == null)
                {
                    throw new InvalidOperationException($"Could not connect profile '{profile.Name}'.");
                }

                var keyboard = Keyboard.current;
                if (keyboard != null && !player.DeviceInfo.ContainsController(keyboard) &&
                    !PlayerContainer.IsControllerTaken(keyboard))
                {
                    player.DisableInputs();
                    player.DeviceInfo.AddController(keyboard);
                    player.EnableInputs();
                }
            }

            _careerPlayer = PlayerContainer.Players.FirstOrDefault(p => !p.Profile.IsBot) ?? PlayerContainer.Players[0];
            AttachGuitars();
            if (!_watchingDevices)
            {
                _watchingDevices = true;
                InputSystem.onDeviceChange += OnDeviceChange;
            }

            var first = PlayerContainer.Players[0];
            first.Profile.GameMode = instrument.ToNativeGameMode();
            first.Profile.CurrentInstrument = instrument;
            first.Profile.CurrentDifficulty = difficulty;
            PlayerContainer.SaveProfiles();

            return Players[0];
        }

        /// <summary>Bot profiles created by <see cref="SetBandmates"/> start with this.</summary>
        private const string BandmatePrefix = "Band: ";

        public IReadOnlyList<int> SetBandmates(IReadOnlyList<BandmateSetup> bandmates)
        {
            if (bandmates is null)
            {
                throw new ArgumentNullException(nameof(bandmates));
            }

            EnsureIdle();

            var wanted = bandmates.Select(b => BandmatePrefix + b.Name).ToList();

            // Drop bandmate bots (and their profiles) that are no longer in the band
            foreach (var profile in PlayerContainer.Profiles
                .Where(p => p.IsBot && p.Name.StartsWith(BandmatePrefix) && !wanted.Contains(p.Name)).ToList())
            {
                var player = PlayerContainer.GetPlayerFromProfile(profile);
                if (player != null)
                {
                    PlayerContainer.DisposePlayer(player);
                }

                PlayerContainer.RemoveProfile(profile);
            }

            var indexes = new List<int>(bandmates.Count);
            for (int i = 0; i < bandmates.Count; i++)
            {
                var setup = bandmates[i];
                var profile = PlayerContainer.Profiles.FirstOrDefault(p => p.IsBot && p.Name == wanted[i]);
                if (profile == null)
                {
                    profile = new YargProfile
                    {
                        Name = wanted[i],
                        IsBot = true,
                        NoteSpeed = 5,
                        HighwayLength = 1,
                        GameMode = setup.Instrument.ToNativeGameMode(),
                    };
                    PlayerContainer.AddProfile(profile);
                }

                profile.GameMode = setup.Instrument.ToNativeGameMode();
                profile.CurrentInstrument = setup.Instrument;
                profile.CurrentDifficulty = setup.Difficulty;

                var player = PlayerContainer.GetPlayerFromProfile(profile)
                    ?? PlayerContainer.CreatePlayerFromProfile(profile, false);
                if (player == null)
                {
                    throw new InvalidOperationException($"Could not connect bandmate '{setup.Name}'.");
                }

                indexes.Add(PlayerContainer.GetPlayerIndex(player));
            }

            PlayerContainer.SaveProfiles();
            return indexes;
        }

        public event Action<MenuInput, bool> MenuInput;

        private static SessionHost Instance => Hooks.Host as SessionHost;

        internal static void RaiseMenuInput(MenuInput input, bool repeat)
        {
            var handlers = Instance?.MenuInput;
            if (handlers == null)
            {
                return;
            }

            try
            {
                handlers(input, repeat);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Front end threw an exception");
            }
        }

        private YargPlayer _careerPlayer;
        private bool _watchingDevices;

        /// <summary>Adds every connected, free five-fret guitar to the front end's player.</summary>
        private void AttachGuitars()
        {
            if (_careerPlayer == null || !PlayerContainer.Players.Contains(_careerPlayer))
            {
                return;
            }

            foreach (var device in InputSystem.devices.OfType<PlasticBand.Devices.FiveFretGuitar>())
            {
                if (_careerPlayer.DeviceInfo.ContainsController(device) || PlayerContainer.IsControllerTaken(device))
                {
                    continue;
                }

                _careerPlayer.DisableInputs();
                _careerPlayer.DeviceInfo.AddController(device);
                _careerPlayer.EnableInputs();
                YargLogger.LogFormatInfo("Front end player picked up guitar {0}", device.displayName);
            }
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected &&
                device is PlasticBand.Devices.FiveFretGuitar)
            {
                AttachGuitars();
            }
        }

        private static void EnsureIdle()
        {
            if (FrontEndSession.IsSongActive)
            {
                throw new InvalidOperationException("A song started by the front end is still active.");
            }

            if (FrontEndSession.IsCalibrationActive)
            {
                throw new InvalidOperationException("Calibration opened by the front end is still showing.");
            }
        }
    }
}
