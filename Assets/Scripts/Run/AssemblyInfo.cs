using System.Runtime.CompilerServices;

// The run tests reach into the shop, roster and party level directly (their mutators are internal).
[assembly: InternalsVisibleTo("Autobattler.Run.Tests")]
