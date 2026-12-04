using System.Runtime.CompilerServices;

// The simulation tests build small results by hand (events and fight results have internal constructors), and the
// simulation and game tests start units at half HP (UnitPlacement.StartingAtHalfHp).
[assembly: InternalsVisibleTo("Autobattler.Simulation.Tests")]
[assembly: InternalsVisibleTo("Autobattler.Game.Tests")]
