using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WorldTour.Core.Writing
{
    /// <summary>
    /// Phase 11C: the print-friendly page of her notebook ("print or save as a page"), as one self-contained HTML text: no scripts but the print
    /// button, no links, images or fonts from anywhere (a strict content policy says so), every piece of her text escaped. One piece per block,
    /// kept whole on a printed page where it fits.
    /// </summary>
    public static class NotebookPage
    {
        static readonly string[] Months = { "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec" };

        /// <summary>"nov 28, 2026" from "2026-11-28" (the text itself when it is not a date).</summary>
        public static string DateLabel(string iso)
        {
            if (iso == null || iso.Length != 10 || iso[4] != '-' || iso[7] != '-') return iso ?? "";
            int m, d;
            if (!int.TryParse(iso.Substring(5, 2), NumberStyles.None, CultureInfo.InvariantCulture, out m) || m < 1 || m > 12) return iso;
            if (!int.TryParse(iso.Substring(8, 2), NumberStyles.None, CultureInfo.InvariantCulture, out d)) return iso;
            return Months[m - 1] + " " + d.ToString(CultureInfo.InvariantCulture) + ", " + iso.Substring(0, 4);
        }

        public static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length + 16);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        /// <summary>The meta line of a piece: "opinion - nov 28, 2026 - 132 words - 25 coins" (finished) or "... - still writing".</summary>
        public static string MetaLine(NotebookPiece p)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(p.Kind)) parts.Add(p.Kind);
            if (!string.IsNullOrEmpty(p.Day)) parts.Add(DateLabel(p.Day));
            int words = p.Done ? p.Words : WritingRules.WordCount(p.Text);
            parts.Add(words + (words == 1 ? " word" : " words"));
            if (p.Coins > 0) parts.Add(p.Coins + " coins");
            if (!p.Done) parts.Add("still writing");
            return string.Join(" - ", parts);
        }

        /// <summary>The whole page for these pieces (in the order given).</summary>
        public static string Html(IList<NotebookPiece> pieces, string heading)
        {
            var sb = new StringBuilder();
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">");
            sb.Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'\">");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
            sb.Append("<title>").Append(Escape(heading)).Append("</title><style>");
            sb.Append("body{font-family:Georgia,'Times New Roman',serif;color:#222;background:#fff;max-width:46em;margin:2em auto;padding:0 1.2em;line-height:1.55}");
            sb.Append("h1{font-size:1.6em;margin:0 0 .2em}p.lead{color:#555;margin:0 0 1.5em}");
            sb.Append("article{border-top:2px solid #b9a7c9;padding:1em 0 1.2em;page-break-inside:avoid;break-inside:avoid}");
            sb.Append("h2{font-size:1.2em;margin:0 0 .2em}.meta{color:#666;font-size:.9em;margin:0 0 .8em}");
            sb.Append(".plan{color:#555;font-size:.9em;margin:0 0 .8em}.text{white-space:pre-wrap;font-size:1.05em}");
            sb.Append(".star{margin:.8em 0 0;padding:.4em .7em;background:#f6f0fb;border-left:4px solid #8a6bb0;font-size:.95em}");
            sb.Append("button{font:inherit;font-size:1em;padding:.5em 1.2em;margin:0 0 1.5em;cursor:pointer}");
            sb.Append("@media print{button,.tip{display:none}body{margin:0;max-width:none}}");
            sb.Append("</style></head><body>");
            sb.Append("<h1>").Append(Escape(heading)).Append("</h1>");
            sb.Append("<p class=\"lead\">").Append(pieces.Count).Append(pieces.Count == 1 ? " piece" : " pieces").Append(" from the songwriter's notebook.</p>");
            sb.Append("<button onclick=\"window.print()\">print or save as pdf</button>");
            sb.Append("<p class=\"tip\">to keep a copy, choose \"save as pdf\" in the print window, or save this page.</p>");
            foreach (NotebookPiece p in pieces)
            {
                sb.Append("<article><h2>").Append(Escape(string.IsNullOrEmpty(p.Title) ? p.Task : p.Title)).Append("</h2>");
                sb.Append("<p class=\"meta\">").Append(Escape(MetaLine(p))).Append("</p>");
                var plan = new List<string>();
                foreach (string s in p.Plan) if (!string.IsNullOrEmpty(s) && s.Trim().Length > 0) plan.Add(Escape(s.Trim()));
                if (plan.Count > 0) sb.Append("<p class=\"plan\">plan: ").Append(string.Join("; ", plan)).Append("</p>");
                sb.Append("<div class=\"text\">").Append(Escape(p.Text)).Append("</div>");
                if (p.Read)
                {
                    sb.Append("<p class=\"star\">read by a grown-up").Append(string.IsNullOrEmpty(p.ReadDay) ? "" : " on " + Escape(DateLabel(p.ReadDay)));
                    if (!string.IsNullOrEmpty(p.Note)) sb.Append(": ").Append(Escape(p.Note));
                    sb.Append("</p>");
                }
                sb.Append("</article>");
            }
            sb.Append("</body></html>");
            return sb.ToString();
        }
    }
}
