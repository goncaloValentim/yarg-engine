using System.Runtime.CompilerServices;

// YARG.Game implements ISessionHost and installs it through Hooks.Host's internal setter.
[assembly: InternalsVisibleTo("YARG.Game")]
