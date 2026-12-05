using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Controlify.Agent.Platform;

internal sealed class AgentUpdater
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };
    public string Status { get; private set; } = "Vérification automatique au démarrage puis toutes les 6 heures";
    private bool _busy;
    public async Task CheckAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            Status = "Recherche d'une mise à jour…";
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/Alln13k/Controlify/releases?per_page=30");
            request.Headers.UserAgent.ParseAdd("Controlify-Updater/1.0");
            using var response = await Http.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var releases = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsArray();
            var installed = typeof(AgentUpdater).Assembly.GetName().Version!;
            var release = releases.Where(r => r is not null && !(bool)r["draft"]!)
                .Select(r => (Node: r!, Version: Parse((string?)r!["tag_name"])))
                .Where(r => r.Version is not null && r.Version > installed)
                .OrderByDescending(r => r.Version).FirstOrDefault();
            if (release.Node is null) { Status = "Agent à jour"; return; }
            var assets = release.Node["assets"]!.AsArray();
            var asset = assets.FirstOrDefault(a => (string?)a?["name"] == "Controlify.Agent.exe")
                ?? assets.FirstOrDefault(a => ((string?)a?["name"])?.StartsWith("Controlify-Windows-x64-", StringComparison.Ordinal) == true && ((string?)a?["name"])?.EndsWith(".zip", StringComparison.Ordinal) == true);
            if (asset is null) throw new IOException("Cette release ne contient pas l'agent Windows.");
            var url = (string)asset["browser_download_url"]!;
            if (!url.StartsWith("https://github.com/Alln13k/Controlify/releases/download/", StringComparison.Ordinal)) throw new IOException("Source de mise à jour refusée.");
            var digest = (string?)asset["digest"];
            if (digest is null || !digest.StartsWith("sha256:", StringComparison.Ordinal)) throw new IOException("Empreinte SHA-256 absente de la release.");
            Status = $"Téléchargement de {release.Node["tag_name"]}…";
            var folder = Path.Combine(Path.GetTempPath(), "Controlify-update-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var download = Path.Combine(folder, "download");
            using (var input = await Http.GetStreamAsync(url))
            await using (var output = File.Create(download)) { await input.CopyToAsync(output); }
            await using (var input = File.OpenRead(download))
            {
                var actual = Convert.ToHexString(await SHA256.HashDataAsync(input));
                if (!actual.Equals(digest[7..], StringComparison.OrdinalIgnoreCase)) throw new IOException("Empreinte de mise à jour incorrecte.");
            }
            var staged = Path.Combine(folder, "Controlify.Agent.exe");
            if (((string)asset["name"]!).EndsWith(".zip", StringComparison.Ordinal))
            {
                using var zip = ZipFile.OpenRead(download);
                var entries = zip.Entries.Where(e => e.FullName == "Controlify.Agent.exe" || e.FullName == "windows/Controlify.Agent.exe").ToArray();
                if (entries.Length != 1) throw new IOException("Archive Windows incompatible.");
                entries[0].ExtractToFile(staged);
            }
            else File.Copy(download, staged);
            var target = Environment.ProcessPath!;
            if (!Path.GetFileName(target).Equals("Controlify.Agent.exe", StringComparison.OrdinalIgnoreCase)) throw new IOException("Exécutez la version publiée pour activer la mise à jour.");
            var start = new ProcessStartInfo(staged) { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("--apply-update"); start.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture)); start.ArgumentList.Add(target);
            _ = Process.Start(start) ?? throw new IOException("Impossible de lancer la mise à jour.");
            UI.TrayContext.Current?.ExitThread();
        }
        catch (Exception ex) { Status = "Mise à jour : " + ex.Message; }
        finally { _busy = false; }
    }
    private static Version? Parse(string? tag) => Version.TryParse(tag?.TrimStart('v').Split('-')[0], out var version) ? version : null;
    public static int Apply(string[] args)
    {
        if (args.Length != 3 || !int.TryParse(args[1], out var pid)) return 3;
        var target = Path.GetFullPath(args[2]);
        var source = Environment.ProcessPath!;
        var backup = target + ".previous";
        var replaced = false;
        try
        {
            try { Process.GetProcessById(pid).WaitForExit(30000); } catch (ArgumentException) { }
            var replacement = target + ".update";
            File.Copy(source, replacement, true);
            var copied = false;
            for (var i = 0; i < 30 && !copied; i++)
            {
                try { File.Replace(replacement, target, backup, true); copied = true; replaced = true; }
                catch (IOException) { Thread.Sleep(1000); }
            }
            if (!copied) throw new IOException("L'agent est encore verrouillé.");
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(target)! });
            return 0;
        }
        catch (Exception ex)
        {
            if (replaced && File.Exists(backup)) { try { File.Copy(backup, target, true); } catch (IOException) { } }
            MessageBox.Show("Mise à jour impossible : " + ex.Message + "\nL'ancienne version est conservée dans " + backup, "Controlify");
            return 4;
        }
    }
}
