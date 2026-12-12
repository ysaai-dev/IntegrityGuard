using System.IO;
using System.Text;
using Markdig;

namespace IntegrityGuard.Desktop.Help;

/// <summary>
/// Renders the shipped <c>USER_GUIDE.md</c> to a styled, self-contained HTML file so it opens
/// in any browser. The Markdown stays the single source; HTML content is refreshed from the shipped guide,
/// independent of preserved deployment timestamps. End users never need a Markdown viewer or file association.
/// </summary>
public static class UserGuideHtml
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseAutoLinks()
        .Build();

    /// <summary>
    /// Ensures an up-to-date HTML copy of the user guide exists in a user-writable location
    /// and returns its full path, or <c>null</c> if the source guide cannot be found.
    /// </summary>
    public static string? EnsureHtml()
    {
        var source = UserGuideLocator.Find();
        if (source is null)
        {
            return null;
        }

        var targetDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "IntegrityGuard",
            "Help");
        Directory.CreateDirectory(targetDirectory);
        var target = Path.Combine(targetDirectory, "UserGuide.html");

        var markdown = File.ReadAllText(source);
        var body = Markdown.ToHtml(markdown, Pipeline);
        var document = BuildDocument(body);
        if (!File.Exists(target) || !string.Equals(File.ReadAllText(target), document, StringComparison.Ordinal))
            File.WriteAllText(target, document, Encoding.UTF8);
        return target;
    }

    private static string BuildDocument(string body) =>
        $$"""
        <!DOCTYPE html>
        <html lang="en">
        <head>
          <meta charset="utf-8" />
          <meta name="viewport" content="width=device-width, initial-scale=1" />
          <title>IntegrityGuard by YSAAI — User guide</title>
          <style>
            :root { color-scheme: light; }
            body {
              font-family: "Segoe UI", -apple-system, system-ui, sans-serif;
              line-height: 1.6;
              color: #1f2328;
              background: #ffffff;
              margin: 0;
              padding: 2.5rem 1.25rem 4rem;
            }
            main { max-width: 820px; margin: 0 auto; }
            h1, h2, h3, h4 { line-height: 1.25; margin-top: 2rem; }
            h1 { font-size: 2rem; border-bottom: 2px solid #EA7528; padding-bottom: .4rem; }
            h2 { font-size: 1.45rem; border-bottom: 1px solid #e5e7eb; padding-bottom: .3rem; }
            h3 { font-size: 1.15rem; }
            a { color: #C2410C; text-decoration: none; }
            a:hover { text-decoration: underline; }
            code {
              background: #f3f4f6;
              padding: .15rem .35rem;
              border-radius: 4px;
              font-family: "Cascadia Code", Consolas, monospace;
              font-size: .9em;
            }
            pre { background: #f3f4f6; padding: 1rem; border-radius: 6px; overflow-x: auto; }
            pre code { background: none; padding: 0; }
            table { border-collapse: collapse; width: 100%; margin: 1rem 0; }
            th, td { border: 1px solid #e5e7eb; padding: .5rem .75rem; text-align: left; vertical-align: top; }
            th { background: #faf5f1; }
            tr:nth-child(even) td { background: #fafafa; }
            hr { border: none; border-top: 1px solid #e5e7eb; margin: 2rem 0; }
            blockquote { border-left: 4px solid #EA7528; margin: 1rem 0; padding: .25rem 1rem; color: #4b5563; }
          </style>
        </head>
        <body>
          <main>
        {{body}}
          </main>
        </body>
        </html>
        """;
}
