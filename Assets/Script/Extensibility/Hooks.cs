using System;

namespace YARG.Extensibility
{
    /// <summary>
    /// Entry point of the extensibility API: the small, stable contract between YARG and an
    /// external front end (for example a career mode living in its own assembly).
    /// </summary>
    /// <remarks>
    /// YARG installs <see cref="Host"/> before the first scene loads. A front end registers itself
    /// with <see cref="Register"/>, typically from a <c>[RuntimeInitializeOnLoadMethod]</c>.
    /// YARG never references front-end code; it only calls the registered interface.
    /// </remarks>
    public static class Hooks
    {
        /// <summary>
        /// Version of this API. Bumped on every breaking change, so a front end can refuse to run
        /// against an engine it was not built for.
        /// </summary>
        public const int ApiVersion = 2;

        /// <summary>The engine side, implemented by YARG.</summary>
        public static ISessionHost Host { get; internal set; }

        /// <summary>The registered front end, or null when YARG runs on its own.</summary>
        public static ICareerFrontEnd FrontEnd { get; private set; }

        /// <summary>Registers the front end. Only one front end can be registered at a time.</summary>
        public static void Register(ICareerFrontEnd frontEnd)
        {
            if (frontEnd is null)
            {
                throw new ArgumentNullException(nameof(frontEnd));
            }

            if (FrontEnd is not null && !ReferenceEquals(FrontEnd, frontEnd))
            {
                throw new InvalidOperationException("A front end is already registered.");
            }

            FrontEnd = frontEnd;
        }

        /// <summary>Removes the registered front end, if it is the given one.</summary>
        public static void Unregister(ICareerFrontEnd frontEnd)
        {
            if (ReferenceEquals(FrontEnd, frontEnd))
            {
                FrontEnd = null;
            }
        }
    }
}
