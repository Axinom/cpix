using System.Reflection;
using System.Runtime.CompilerServices;

// Axinom.Cpix.V23: the CPIX 2.3 implementation, split off from Axinom.Cpix 2.7.1 so that it can be
// used side by side with Axinom.Cpix, which follows the latest CPIX version.
// This file is separate from Resources/SolutionAssemblyInfo.cs, which versions the Axinom.Cpix package.

// This is the real version number, used in NuGet packages and for display purposes.
[assembly: AssemblyFileVersion("2.7.1")]

// Only use major version here, with others kept at zero, for correct assembly binding logic.
[assembly: AssemblyVersion("2.0.0")]

[assembly: InternalsVisibleTo("Axinom.Cpix.V23.Tests")]
