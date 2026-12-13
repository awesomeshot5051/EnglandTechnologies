using Markdig;
using Microsoft.AspNetCore.Mvc;

namespace EnglandTechnologies.Controllers;

public class DocsController : Controller
{
    public IActionResult Index() => View(); // Points to Index.cshtml (Home Lab Overview)

    [Route("/docs/cisco-firewall-england")]
    public IActionResult CiscoFirewall() => View();

    [Route("/docs/database-server-england")]
    public IActionResult DatabaseServer() => View();

    [Route("/docs/file-server-england")]
    public IActionResult FileServer() => View();

    [Route("/docs/file-extension-england")]
    public IActionResult FileExtension() => View();

    [Route("/docs/network-england")]
    public IActionResult NetworkServer() => View();

    [Route("/docs/vpn-server-england")]
    public IActionResult VpnServer() => View();
    
    [Route("/docs/WhyOffline")]
    public IActionResult WhyOffline() => View();
    
    [Route("/docs/ETVaultGuard")]
    public IActionResult EtVaultGuard() => View();

    private static readonly Dictionary<string, (string File, string Title)> VaultGuardDocs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["readme"] = ("README.md", "README"),
        ["changelog"] = ("CHANGELOG.md", "Changelog"),
        ["license"] = ("LICENSE.md", "License"),
        ["security"] = ("SECURITY.md", "Security Policy"),
    };

    // Links inside the markdown files, mapped to pages on this site.
    private static readonly (string From, string To)[] VaultGuardLinks =
    {
        ("CHANGELOG.md", "/docs/ETVaultGuard/changelog"),
        ("ROADMAP.md", "/docs/ETVaultGuard/roadmap"),
        ("LICENSE.md", "/docs/ETVaultGuard/license"),
        ("SECURITY.md", "/docs/ETVaultGuard/security"),
        ("README.md", "/docs/ETVaultGuard/readme"),
    };

    [Route("/docs/ETVaultGuard/roadmap")]
    public async Task<IActionResult> EtVaultGuardRoadmap([FromServices] EnglandTechnologies.Models.VaultGuardGithub gh)
    {
        var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
        var roadmap = await gh.MarkdownAsync("ROADMAP.md");
        if (roadmap == null) return NotFound();

        // Split ROADMAP.md into its "## " sections.
        var sections = new List<(string Title, string Html)>();
        foreach (var part in System.Text.RegularExpressions.Regex.Split(roadmap, @"^## ", System.Text.RegularExpressions.RegexOptions.Multiline).Skip(1))
        {
            var nl = part.IndexOf('\n');
            var body = nl < 0 ? "" : part[(nl + 1)..];
            var html = Markdig.Markdown.ToHtml(body, pipeline);
            html = System.Text.RegularExpressions.Regex.Replace(html, "href=\"(docs/[^\"]+)\"",
                "href=\"https://github.com/awesomeshot5051/ETVaultGuard/blob/master/$1\" target=\"_blank\" rel=\"noopener noreferrer\"");
            sections.Add((part[..(nl < 0 ? part.Length : nl)].Trim(), html));
        }

        // Shipped releases come from the changelog headings: "## [11.0] - 2026-12-11".
        var shipped = new List<(string Version, string Date)>();
        var log = await gh.MarkdownAsync("CHANGELOG.md");
        if (log != null)
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(log, @"^## \[([^\]]+)\]\s*-\s*(\S+)", System.Text.RegularExpressions.RegexOptions.Multiline))
                if (char.IsDigit(m.Groups[1].Value[0])) shipped.Add((m.Groups[1].Value, m.Groups[2].Value));

        return View("ETVaultGuardRoadmap", (sections, shipped));
    }

    [Route("/docs/ETVaultGuard/{page}")]
    public async Task<IActionResult> EtVaultGuardDoc(string page, [FromServices] EnglandTechnologies.Models.VaultGuardGithub gh)
    {
        if (!VaultGuardDocs.TryGetValue(page, out var doc)) return NotFound();

        var md = await gh.MarkdownAsync(doc.File);
        if (md == null) return NotFound();

        var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
        var html = Markdig.Markdown.ToHtml(md, pipeline);
        foreach (var (from, to) in VaultGuardLinks)
        {
            html = html.Replace($"href=\"{from}\"", $"href=\"{to}\"");
            html = html.Replace($"href=\"{from}#", $"href=\"{to}#");
        }
        // Other repo files (docs/API.md and so on) are only in the repository.
        html = System.Text.RegularExpressions.Regex.Replace(html, "href=\"(docs/[^\"]+)\"",
            "href=\"https://github.com/awesomeshot5051/ETVaultGuard/blob/main/$1\" target=\"_blank\" rel=\"noopener noreferrer\"");
        html = html.Replace("href=\"LICENSE.md\"", "href=\"/docs/ETVaultGuard/license\"");

        ViewData["DocTitle"] = doc.Title;
        return View("ETVaultGuardDoc", (object)html);
    }

    [Route("/docs/ETVaultGuard/Download")]
    public IActionResult EtVaultGuardDownload() => View("ETVaultGuardDownload");
}