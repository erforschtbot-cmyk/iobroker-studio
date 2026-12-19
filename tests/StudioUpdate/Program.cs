using System.Text.Json;
using IoBrokerTool.Services;
using System.IO.Compression;
using System.Security.Cryptography;

static void Expect(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("OK: " + name);
}
if (args is ["--exe", var exe, var target])
{
    var version = StudioUpdate.ReadVersion(exe);
    Expect(version.ToString() == target,"EXE-Version " + version);
}
var now = new Version(1,2,43,0);
StudioUpdate? Parse(string tag, bool preview = false, bool draft = false, string? body = null) =>
    StudioUpdate.Parse(JsonSerializer.Serialize(new { tag_name = tag, prerelease = preview, draft, body = body ?? "SHA-256: `" + new string('a',64) + "`" }), now);
Expect(Parse("v1.2.43") == null && Parse("v1.2.42") == null, "Kein Downgrade oder gleiches Update");
Expect(Parse("v1.2.100")?.Version.Build == 100, "Numerischer Vergleich");
Expect(Parse("v1.3.0", true) == null && Parse("v2.0.0", false, true) == null, "Keine Vorabversionen/Entwürfe");
try { Parse("v1.3.0", body: "ohne Hash"); throw new Exception(); } catch (InvalidDataException) { Console.WriteLine("OK: fehlender Hash"); }
var root = Directory.CreateTempSubdirectory().FullName;
try
{
    var zip = Path.Combine(root,"test.zip");
    using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
    {
        foreach (var name in StudioUpdate.Files.Append("../other.txt"))
        {
            using var writer = new StreamWriter(z.CreateEntry("ioBroker Studio/" + name).Open());
            writer.Write("neu");
        }
    }
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip)));
    try { StudioUpdate.VerifyAndExtract(zip, new string('0',64),root); throw new Exception(); } catch (InvalidDataException) { Console.WriteLine("OK: falscher Hash"); }
    foreach (var name in StudioUpdate.Files) File.WriteAllText(Path.Combine(root,name),"alt");
    foreach (var mode in new[]{"missing", "restart", "success"})
    {
        var work = Path.Combine(root,mode);
        var stage = Path.Combine(work,"new");
        StudioUpdate.VerifyAndExtract(zip,hash,stage);
        Expect(!File.Exists(Path.Combine(work,"other.txt")),"Nur Programmdateien");
        if (mode == "missing") File.Delete(Path.Combine(stage,StudioUpdate.Exe));
        try { StudioUpdate.ReplaceFiles(root,work,()=>{ if (mode == "restart") throw new IOException(); }); }
        catch (IOException) when (mode != "success") { }
        Expect(StudioUpdate.Files.All(n=>File.ReadAllText(Path.Combine(root,n)) == (mode == "success" ? "neu" : "alt")),mode);
    }
    if (args is ["--live", var expected])
    {
        var update = await StudioUpdate.Check(new Version(1,0,0)) ?? throw new Exception();
        Expect(update.Version.ToString()==expected, "GitHub Latest " + expected);
        var file = Path.Combine(root,"live.zip");
        await update.Download(file, new Progress<double>(), CancellationToken.None);
        StudioUpdate.VerifyAndExtract(file,update.Hash,Path.Combine(root,"live"));
        Expect(StudioUpdate.ReadVersion(Path.Combine(root,"live",StudioUpdate.Exe)) == update.Version, "GitHub-EXE stimmt mit Tag überein");
        Console.WriteLine("OK: Live-Download " + update.Hash);
    }
}
finally { Directory.Delete(root,true); }
