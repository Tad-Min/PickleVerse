#if UNITY_EDITOR
using System;

namespace PickleVerse.Testing.CiRunner
{
    public static class PlayModeCi
    {
        // GameCI needs an execute method. Unity's native -runTests integration owns the async run and editor exit.
        public static void Run()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg.Equals("-runTests", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("PlayMode CI requires Unity's -runTests command-line option.");
        }
    }
}
#endif
