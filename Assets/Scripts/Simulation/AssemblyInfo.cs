using System.Runtime.CompilerServices;

// The simulation tests build small results by hand (events and fight results have internal constructors).
[assembly: InternalsVisibleTo("Autobattler.Simulation.Tests")]
