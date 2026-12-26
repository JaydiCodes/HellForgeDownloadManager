using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HellForgeDownloadManager.Core;

namespace HellForgeDownloadManager.Adapters;

public sealed class StateException(string message, Exception? inner = null) : Exception(message, inner);

public static class JsonFile
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static T? Read<T>(string file) where T : class => File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), Options) : null;

    // Whole or not at all: written beside the file, flushed to the disk, then renamed over it.
    public static void Write<T>(string file, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temporary = file + ".new";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, value, Options);
            stream.Flush(flushToDisk: true);
        }
        File.Move(temporary, file, overwrite: true);
    }
}

// The manager's folder in %LocalAppData%: settings.json, the log, and a folder for each installation.
public sealed class ManagerFolder(string root)
{
    public sealed record Settings(string? Installation);

    public static ManagerFolder Default()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return MovedFrom(Path.Combine(local, "JedsDead", "HellForgeDownloadManager"), Path.Combine(local, "JDHDM", "HellForgeDownloadManager"));
    }

    // Early builds used the old folder. It moves whole or not at all; while something holds it open, it stays in use.
    public static ManagerFolder MovedFrom(string old, string current)
    {
        if (Directory.Exists(current) || !Directory.Exists(old)) return new(current);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(current)!);
            Directory.Move(old, current);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return new(old); }
        try { Directory.Delete(Path.GetDirectoryName(old)!); } // only when it is empty
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return new(current);
    }

    public string Root => root;
    string SettingsFile => Path.Combine(root, "settings.json");

    public string? LastInstallation
    {
        get
        {
            // only a remembered choice: without it the player picks the folder again
            try { return JsonFile.Read<Settings>(SettingsFile)?.Installation; }
            catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException) { return null; }
        }
        set => JsonFile.Write(SettingsFile, new Settings(value));
    }

    public JsonStateStore Open(string installation) => new(root, installation);
}

// One installation's state. Held open by one manager at a time, so two windows never replace mods at once.
public sealed class JsonStateStore : IStateStore, IDisposable
{
    readonly string folder;
    readonly string installation;
    readonly FileStream hold;

    public JsonStateStore(string root, string installation)
    {
        this.installation = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installation));
        var key = SHA256.HashData(Encoding.UTF8.GetBytes(this.installation.ToUpperInvariant()));
        folder = Path.Combine(root, "installations", Convert.ToHexStringLower(key)[..16]);
        Directory.CreateDirectory(folder);
        try { hold = new FileStream(Path.Combine(folder, "in-use.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException error) { throw new StateException("Another Download Manager window has this installation open.", error); }
        try
        {
            Directory.CreateDirectory(BackupFolder);
            Directory.CreateDirectory(StagingFolder);
            CleanStaging();
        }
        catch { hold.Dispose(); throw; }
    }

    string StateFile => Path.Combine(folder, "state.json");
    public string StagingFolder => Path.Combine(folder, "staging");
    public string BackupFolder => Path.Combine(folder, "backups");

    // A damaged file is not replaced by an empty one: it may name an unfinished update and its backup.
    public InstallState Load()
    {
        InstallState? state;
        try { state = JsonFile.Read<InstallState>(StateFile); }
        catch (JsonException error) { throw new StateException($"The manager's saved state is damaged. Move {StateFile} away to start again; backups are in {BackupFolder}.", error); }
        if (state == null) return new(installation);
        return state.Format == 1 ? Here(state with { Installation = installation })
            : throw new StateException("The saved state is from a newer Download Manager. Update the manager.");
    }

    // Saved paths are absolute, so they are pointed at this folder again after it has moved.
    InstallState Here(InstallState state) => state with
    {
        Backups = [.. state.Backups.Select(b => b with { File = Here(b.File) })],
        Pending = state.Pending is { } pending
            ? pending with { BackupFile = Here(pending.BackupFile), StagedFile = pending.StagedFile is { } staged ? Here(staged) : null }
            : null,
    };

    string Here(string file)
    {
        var own = Path.Combine("installations", Path.GetFileName(folder)) + Path.DirectorySeparatorChar;
        var at = file.LastIndexOf(Path.DirectorySeparatorChar + own, StringComparison.OrdinalIgnoreCase);
        return at < 0 ? file : Path.Combine(folder, file[(at + 1 + own.Length)..]);
    }

    public void Save(InstallState state) => JsonFile.Write(StateFile, state);

    // Downloads an earlier window left behind, except the one of an unfinished update.
    void CleanStaging()
    {
        var used = Path.GetDirectoryName(Load().Pending?.StagedFile);
        foreach (var left in Directory.GetDirectories(StagingFolder))
            if (!left.Equals(used, StringComparison.OrdinalIgnoreCase)) Folders.TryDelete(left);
    }

    public void Dispose() => hold.Dispose();
}
