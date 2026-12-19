using System.Diagnostics;
using System.Reflection.PortableExecutable;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IoBrokerTool.Services;

internal sealed record StudioUpdate(Version Version, string Hash)
{
    const string Repo = "erforschtbot-cmyk/iobroker-studio";
    internal const string Exe = "ioBroker Studio.exe";
    internal static readonly string[] Files = ["av_libglesv2.dll", "libHarfBuzzSharp.dll", "libSkiaSharp.dll", Exe];
    static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    { Timeout = TimeSpan.FromMinutes(5), MaxResponseContentBufferSize = 1024 * 1024 };
    static StudioUpdate() => Client.DefaultRequestHeaders.UserAgent.ParseAdd("ioBroker-Studio/1.0");
    internal static Version Current => typeof(StudioUpdate).Assembly.GetName().Version!;
    internal string Url => $"https://raw.githubusercontent.com/{Repo}/v{Version}/download/ioBroker-Studio-{Version}-Windows-x64.zip";

    internal static StudioUpdate? Parse(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        if (r.GetProperty("draft").GetBoolean() || r.GetProperty("prerelease").GetBoolean()) return null;
        var tag = r.GetProperty("tag_name").GetString() ?? "";
        if (!Regex.IsMatch(tag, @"\Av[0-9]+\.[0-9]+\.[0-9]+\z") || !Version.TryParse(tag[1..], out var version))
            throw new InvalidDataException("Unbekanntes Versionsformat auf GitHub.");
        if (version <= current) return null;
        var hash = Regex.Match(r.GetProperty("body").GetString() ?? "", @"(?im)^SHA-256: *`?([a-f0-9]{64})`?\s*$");
        if (!hash.Success) throw new InvalidDataException("Die SHA-256-Prüfsumme fehlt im Release. Bitte manuell prüfen.");
        return new(version, hash.Groups[1].Value);
    }

    internal static async Task<StudioUpdate?> Check(Version current)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        using var response = await Client.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest", timeout.Token);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(timeout.Token), current);
    }

    internal async Task Download(string file, IProgress<double> progress, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromMinutes(5));
        using var response = await Client.GetAsync(Url, HttpCompletionOption.ResponseHeadersRead, limit.Token);
        response.EnsureSuccessStatusCode();
        await using var input = await response.Content.ReadAsStreamAsync(limit.Token);
        await using var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true);
        var buffer = new byte[131072];
        while (await input.ReadAsync(buffer, limit.Token) is int count && count > 0)
        {
            if (output.Length + count > 200_000_000) throw new InvalidDataException("Update zu groß.");
            await output.WriteAsync(buffer.AsMemory(0, count), limit.Token);
            if (response.Content.Headers.ContentLength is > 0 and long total) progress.Report((double)output.Position / total);
        }
    }

    internal static void VerifyAndExtract(string zip, string hash, string dest)
    {
        using var stream = File.OpenRead(zip);
        if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(hash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Prüfsumme stimmt nicht. Update wurde abgebrochen.");
        stream.Position = 0;
        using var archive = new ZipArchive(stream);
        Directory.CreateDirectory(dest);
        foreach (var name in Files)
        {
            var entry = archive.Entries.Single(e => e.FullName == "ioBroker Studio/" + name);
            if (entry.Length is <= 0 or > 300_000_000) throw new InvalidDataException("Ungültige Programmdatei.");
            entry.ExtractToFile(Path.Combine(dest, name));
        }
    }

    // Read the apphost's RT_VERSION resource, not versions of bundled DLLs.
    internal static Version ReadVersion(string path)
    {
        using var file = File.OpenRead(path);
        using var pe = new PEReader(file);
        var rva = pe.PEHeaders.PEHeader?.ResourceTableDirectory.RelativeVirtualAddress ?? 0;
        if (rva == 0) throw new InvalidDataException("Keine Windows-Versionsressource.");
        var resources = pe.GetSectionData(rva);
        int Entry(int offset, int? wanted, bool directory)
        {
            var reader = resources.GetReader();
            reader.Offset = checked(offset + 12);
            int count = reader.ReadUInt16() + reader.ReadUInt16();
            for (int i = 0; i < count; i++)
            {
                int key = reader.ReadInt32(), address = reader.ReadInt32();
                if ((wanted == null || key == wanted) && (address < 0) == directory)
                    return address & int.MaxValue;
            }
            throw new InvalidDataException("Windows-Version nicht gefunden.");
        }
        var data = resources.GetReader();
        data.Offset = Entry(Entry(Entry(0, 16, true), null, true), null, false);
        var info = pe.GetSectionData(data.ReadInt32()).GetReader();
        info.Offset = 40; // VS_VERSION_INFO header, UTF-16 key and alignment
        if (info.ReadUInt32() != 0xFEEF04BD) throw new InvalidDataException("Ungültige Windows-Version.");
        info.ReadUInt32();
        var ms = info.ReadUInt32();
        var ls = info.ReadUInt32();
        return new Version((int)(ms >> 16), (int)(ms & 65535), (int)(ls >> 16));
    }

    internal async Task Prepare(IProgress<double> progress, CancellationToken token)
    {
        var root = AppContext.BaseDirectory;
        if (!OperatingSystem.IsWindows() || !string.Equals(Environment.ProcessPath, Path.Combine(root, Exe), StringComparison.OrdinalIgnoreCase))
            throw new IOException("Bitte die entpackte Windows-Version unter dem Originalnamen ioBroker Studio.exe starten.");
        var work = Path.Combine(root, ".studio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            var zip = Path.Combine(work, "update.zip");
            await Download(zip, progress, token);
            await Task.Run(() => VerifyAndExtract(zip, Hash, Path.Combine(work, "new")), token);
            if (ReadVersion(Path.Combine(work, "new", Exe)) != Version)
                throw new InvalidDataException("Die Programmversion passt nicht zum GitHub-Release.");
            File.Delete(zip);
            token.ThrowIfCancellationRequested();
            var helper = Path.Combine(work, "Updater.exe");
            File.Copy(Environment.ProcessPath!, helper);
            using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, work.Split(Path.DirectorySeparatorChar).Last());
            using var proc = Process.Start(new ProcessStartInfo(helper) { UseShellExecute = false, WorkingDirectory = work,
                ArgumentList = { "--studio-apply", Environment.ProcessId.ToString(), Version.ToString() } }) ?? throw new IOException("Updater konnte nicht gestartet werden.");
            if (!await Task.Run(() => ready.WaitOne(15000))) throw new IOException("Updater konnte nicht starten. Bitte ZIP manuell installieren.");
        }
        catch { try { Directory.Delete(work, true); } catch { } throw; }
    }

    internal static void ReplaceFiles(string root, string work, Action launch)
    {
        var backup = Directory.CreateDirectory(Path.Combine(work, "old")).FullName;
        var changed = new Stack<string>();
        try
        {
            foreach (var name in Files)
            {
                File.Replace(Path.Combine(work, "new", name), Path.Combine(root, name), Path.Combine(backup, name));
                changed.Push(name);
            }
            launch();
        }
        catch
        {
            while (changed.TryPop(out var name)) File.Move(Path.Combine(backup, name), Path.Combine(root, name), true);
            throw;
        }
    }

    internal static void Apply(string pid, string version)
    {
        if (!OperatingSystem.IsWindows()) return;
        var work = new DirectoryInfo(AppContext.BaseDirectory);
        if (!Regex.IsMatch(work.Name, @"^\.studio-[a-f0-9]{32}$") || Path.GetFileName(Environment.ProcessPath) != "Updater.exe" ||
            !int.TryParse(pid, out var id) || !Version.TryParse(version, out var next) || next <= Current) return;
        var root = work.Parent!.FullName;
        var exe = Path.Combine(root, Exe);
        ProcessStartInfo Start(string arg) => new(exe) { UseShellExecute = false, WorkingDirectory = root, ArgumentList = { arg, work.Name, Environment.ProcessId.ToString() } };
        try
        {
            using var parent = Process.GetProcessById(id);
            using var ready = EventWaitHandle.OpenExisting(work.Name);
            if (!string.Equals(parent.MainModule?.FileName, exe, StringComparison.OrdinalIgnoreCase)) return;
            ready.Set();
            if (!parent.WaitForExit(60000)) return;
        }
        catch { return; }
        try
        {
            using var opened = new EventWaitHandle(false, EventResetMode.ManualReset, work.Name + "-opened");
            ReplaceFiles(root, work.FullName, () =>
            {
                using var child = Process.Start(Start("--studio-updated")) ?? throw new IOException("Neustart fehlgeschlagen.");
                // Never overwrite files underneath a running, possibly slow application.
                while (!opened.WaitOne(250))
                {
                    if (!child.HasExited) continue;
                    if (opened.WaitOne(0)) break;
                    throw new IOException("Startfehler nach Update.");
                }
            });
        }
        catch (Exception ex)
        {
            try { File.WriteAllText(Path.Combine(work.FullName, "error.txt"), ex.Message); Process.Start(Start("--studio-failed")); } catch { }
        }
    }

    internal static async Task Cleanup(string folder, string pid)
    {
        if (!OperatingSystem.IsWindows() || !Regex.IsMatch(folder, @"\A\.studio-[a-f0-9]{32}\z") || !int.TryParse(pid, out var id)) return;
        try
        {
            using (var opened = EventWaitHandle.OpenExisting(folder + "-opened")) opened.Set();
            try { using var helper = Process.GetProcessById(id); if (!await Task.Run(() => helper.WaitForExit(15000))) return; }
            catch (ArgumentException) { }
            var work = Path.Combine(AppContext.BaseDirectory, folder);
            if ((File.GetAttributes(work) & FileAttributes.ReparsePoint) != 0) return;
            foreach (var dir in new[] { "new", "old" })
            {
                var path = Path.Combine(work, dir);
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return;
                foreach (var name in Files) File.Delete(Path.Combine(path, name));
                Directory.Delete(path);
            }
            File.Delete(Path.Combine(work, "Updater.exe"));
            Directory.Delete(work);
        }
        catch (IOException) { } catch (UnauthorizedAccessException) { } catch (WaitHandleCannotBeOpenedException) { }
    }
}
