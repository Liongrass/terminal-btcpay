using System.Text.RegularExpressions;
using Xunit;

namespace BTCPayServer.Plugins.LightningTerminal.UnitTests;

/// <summary>
/// Rules about the plugin's Razor markup that compile cleanly and only go wrong in a browser.
/// </summary>
public class ViewMarkupTests
{
    /// <summary>The plugin's view sources, copied next to the tests by the project file.</summary>
    private static readonly string ViewRoot = Path.Combine(AppContext.BaseDirectory, "Views");

    private static readonly string[] ViewFiles = Directory.Exists(ViewRoot)
        ? Directory.EnumerateFiles(ViewRoot, "*.cshtml", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .ToArray()
        : [];

    /// <summary>An inline event handler attribute (onclick, onchange, ...) and its value, either quote style.</summary>
    private static readonly Regex InlineHandler = new(
        """(?<=\s)on[a-z]+\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)')""",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [Fact]
    public void ThereAreViewSourcesToCheck()
    {
        // The rule below is vacuously true if the project file stopped copying the views over.
        Assert.NotEmpty(ViewFiles);
    }

    [Fact]
    public void NoInlineEventHandlerInterpolatesAValue()
    {
        // A Razor expression inside a handler goes wrong two ways, and neither shows up anywhere but a
        // browser. Razor HTML-encodes it, but the browser decodes the attribute before running it as
        // script, so a value with a quote in it - litd's account labels, which an admin LNC session can
        // set - breaks out into code. And BTCPay's CSP admits inline handlers only by a hash of their
        // encoded text, so the same value gets the handler blocked outright: a `return confirm(...)`
        // then never runs and the form submits unconfirmed. Pass values through a data- attribute and
        // read them from `this.dataset` in a constant handler instead.
        var offenders = new List<string>();
        foreach (var file in ViewFiles)
        {
            var text = File.ReadAllText(file);
            foreach (Match match in InlineHandler.Matches(text))
            {
                if (!match.Groups["value"].Value.Contains('@'))
                    continue;

                var line = text.AsSpan(0, match.Index).Count('\n') + 1;
                offenders.Add($"{Path.GetRelativePath(ViewRoot, file)}:{line}: {match.Value}");
            }
        }

        Assert.Empty(offenders);
    }
}
