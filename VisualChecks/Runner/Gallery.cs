using System.Net;
using System.Text;

namespace FrostBound.VisualChecks;

internal static class Gallery
{
    internal static void Write(string folder, Report report)
    {
        var html = new StringBuilder("""
            <!doctype html><html lang="en"><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <title>FrostBound • Visual checks</title>
            <style>
            body{margin:auto;padding:32px 4vw 80px;max-width:1400px;background:#101c25;color:#e8f1f4;font:16px/1.55 system-ui}
            h1,h2,p,figure{margin:0}h2{font-size:18px;margin:28px 0 8px}p,figcaption{color:#b6cbd5}
            a{color:#9fd5eb}img{display:block;width:100%;border-radius:5px;background:#203441}
            section{display:grid;grid-template-columns:1fr 1fr;gap:16px}figcaption{margin:6px 0}
            header{display:flex;gap:12px;align-items:center;flex-wrap:wrap;margin-bottom:10px}
            strong{padding:3px 12px;border-radius:5px;color:#0b2128;background:#8fe5c2}
            .fail{background:#ff9b84}li{overflow-wrap:anywhere;color:#ffbaa8}
            @media(max-width:760px){section{grid-template-columns:1fr}}
            </style><header><h1>FrostBound / LakeRegion</h1>
            """);
        html.Append(report.Passed ? "<strong>PASS</strong>" : "<strong class='fail'>FAIL</strong>");
        html.Append($"<a href='result.json'>Run details</a> <a href='host.log'>Server log</a></header><p>{report.ElapsedSeconds:F1} s");
        foreach (var (role, client) in report.Clients)
            html.Append($" &nbsp; · &nbsp; {role} exit {client.ExitCode}, audio peak {client.Peak} &nbsp; <a href='{role}/probe.log'>Probe log</a>");
        html.Append("</p>");
        if (report.Errors.Count > 0)
        {
            html.Append("<ul>");
            foreach (var error in report.Errors) html.Append($"<li>{WebUtility.HtmlEncode(error)}</li>");
            html.Append("</ul>");
        }
        void Row(string label, string file)
        {
            html.Append($"<h2>{label}</h2><section>");
            foreach (string role in new[] { "A", "B" })
            {
                string path = $"{role}/{file}.png";
                html.Append($"<figure><figcaption>Client {role} watching {(role == "A" ? "B" : "A")}</figcaption>");
                html.Append(File.Exists(Path.Combine(folder, path))
                    ? $"<a href='{path}'><img loading='lazy' src='{path}' alt='{label} in client {role}'></a>"
                    : "<p>Frame unavailable</p>");
                html.Append("</figure>");
            }
            html.Append("</section>");
        }
        foreach (var pose in Pose.Steps)
        {
            string label = pose.Label.Replace("-", " / ");
            Row("Observer · " + label, pose.Label);
            if (pose.PlayerView) Row("Player camera · " + label, "player-" + pose.Label);
        }
        File.WriteAllText(Path.Combine(folder, "index.html"), html.Append("</html>").ToString());
    }
}
