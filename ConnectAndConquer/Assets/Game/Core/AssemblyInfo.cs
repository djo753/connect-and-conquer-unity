using System.Runtime.CompilerServices;

// Lets the EditMode test assembly reach the internal test-support hooks on
// Simulation (those hooks are themselves #if UNITY_EDITOR only).
[assembly: InternalsVisibleTo("CC.Tests.EditMode")]
