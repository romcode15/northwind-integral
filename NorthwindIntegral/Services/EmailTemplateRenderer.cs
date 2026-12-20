using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace NorthwindIntegral.Services;

public sealed class EmailTemplateRenderer(IWebHostEnvironment environment)
{
    public string Render(string name, IReadOnlyDictionary<string, string> values)
    {
        if (name is not ("OrderCreated" or "IdentityMessage")) throw new ArgumentException("Plantilla desconocida.", nameof(name));
        var template = File.ReadAllText(Path.Combine(environment.ContentRootPath, "EmailTemplates", name + ".html"));
        // One pass prevents user input containing another placeholder from being expanded.
        return Regex.Replace(template, @"\{\{([A-Za-z]+)\}\}", match =>
            values.TryGetValue(match.Groups[1].Value, out var value)
                ? HtmlEncoder.Default.Encode(value) : throw new InvalidOperationException("Falta un dato de plantilla."));
    }
}
