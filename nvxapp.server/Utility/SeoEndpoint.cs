using System.Text;

namespace nvxapp.server.Utility
{
    /*
     Indicizzazione nei motori di ricerca (docs/ANALISI_INFRASTRUCTURE_SEO.md, fase F1):
        - /robots.txt: consente le pagine pubbliche, esclude API, hub, MCP e area riservata; indica la sitemap.
          Con "Seo:Indexable" = false (ambienti di prova) esclude tutto il sito.
        - /sitemap.xml: le pagine pubbliche (vetrina e documenti legali).
     L'indirizzo base e' App:PublicUrl, altrimenti quello della richiesta.
     Le pagine vanno tenute allineate con il client: SEO_PAGINE_PUBBLICHE (seo.service.ts) e LEGAL_DOCUMENTS (legal-documents.ts).
    */
    public static class SeoEndpoint
    {
        private static readonly string[] PaginePubbliche = { "/home", "/features", "/pricing", "/about", "/contact", "/legal" };

        private static readonly string[] DocumentiLegali =
        {
            "about", "contact", "freePlan", "faq", "accessibility", "privacy", "cookies", "rights", "retention",
            "security", "ai", "subprocessors", "terms", "dpa", "employeeNotice"
        };

        // aree non da indicizzare: API, hub SignalR, MCP, Hangfire (l'area riservata ha comunque robots noindex dal client)
        private static readonly string[] Escluse = { "/api/", "/chathub", "/mcp", "/hangfire", "/health" };

        public static void Map(WebApplication app)
        {
            var cfg = app.Configuration;
            bool indicizzabile = !string.Equals(cfg["Seo:Indexable"], "false", StringComparison.OrdinalIgnoreCase);

            string Base(HttpRequest req)
            {
                var pub = cfg["App:PublicUrl"];
                return (string.IsNullOrWhiteSpace(pub) ? $"{req.Scheme}://{req.Host}" : pub).TrimEnd('/');
            }

            app.MapGet("/robots.txt", (HttpRequest req) =>
            {
                var sb = new StringBuilder();
                sb.Append("User-agent: *\n");
                if (!indicizzabile)
                {
                    sb.Append("Disallow: /\n");
                    return Results.Text(sb.ToString(), "text/plain; charset=utf-8");
                }
                foreach (var e in Escluse)
                    sb.Append("Disallow: ").Append(e).Append('\n');
                sb.Append("Allow: /\n\n");
                sb.Append("Sitemap: ").Append(Base(req)).Append("/sitemap.xml\n");
                return Results.Text(sb.ToString(), "text/plain; charset=utf-8");
            });

            app.MapGet("/sitemap.xml", (HttpRequest req) =>
            {
                if (!indicizzabile)
                    return Results.NotFound();

                var b = Base(req);
                var sb = new StringBuilder();
                sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
                sb.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
                foreach (var p in PaginePubbliche)
                    Url(sb, b + p, p == "/home" ? "1.0" : "0.8");
                foreach (var d in DocumentiLegali)
                    Url(sb, b + "/legal/" + d, "0.3");
                sb.Append("</urlset>\n");
                return Results.Text(sb.ToString(), "application/xml; charset=utf-8");
            });
        }

        private static void Url(StringBuilder sb, string loc, string priorita)
        {
            sb.Append("  <url><loc>").Append(System.Security.SecurityElement.Escape(loc)).Append("</loc><priority>")
              .Append(priorita).Append("</priority></url>\n");
        }
    }
}
