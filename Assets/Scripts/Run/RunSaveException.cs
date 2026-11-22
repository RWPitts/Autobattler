using System;

namespace Autobattler.Run
{
    /// <summary>A save that cannot be loaded: an unknown version, missing parts, or values that do not fit the rules or the content.</summary>
    public sealed class RunSaveException : Exception
    {
        public RunSaveException(string message)
            : base(message)
        {
        }

        /// <summary>Throws when a loaded value is wrong.</summary>
        internal static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new RunSaveException(message);
            }
        }
    }
}
