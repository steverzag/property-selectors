using System.Globalization;
using System.Runtime.CompilerServices;

namespace Steverzag.PropertySelectors.Tests;

/// <summary>
/// Runs a whole test project under the culture named in the <c>TEST_CULTURE</c> environment variable, as CI does for
/// <c>tr-TR</c> and <c>de-DE</c>, and one test under a culture of its own (decision 177).
/// </summary>
internal static class TestCulture
{
    internal static string? Requested => Environment.GetEnvironmentVariable("TEST_CULTURE") is { Length: > 0 } name ? name : null;

    [ModuleInitializer]
    internal static void Apply()
    {
        if (Requested is not { } name)
            return;

        var culture = CultureInfo.GetCultureInfo(name);
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
    }

    internal static void Under(string name, Action test)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
        try
        {
            test();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}

public class TestCultureTests
{
    // Without this, a run whose culture didn't take effect would pass and look like proof.
    [Fact]
    public void TheRequestedCulture_IsInEffect()
    {
        if (TestCulture.Requested is { } name)
            Assert.Equal(name, CultureInfo.CurrentCulture.Name);
    }
}
