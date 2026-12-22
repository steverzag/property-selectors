using Steverzag.PropertySelectors.Registration;

namespace Steverzag.PropertySelectors.Analyzers.Tests.Models;

// A function declared for SelectorRegistry.RegisterAssembly in a referenced assembly, as a shared library of custom
// functions would. It's never registered: the analyzer only reads the name.
[SelectorToken("Clamp")]
public class ClampFunction
{
}
