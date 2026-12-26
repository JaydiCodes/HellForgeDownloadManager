using Avalonia.Media.Imaging;
using HellForgeDownloadManager.Core;

namespace HellForgeDownloadManager.App;

// One line of the list: a mod, what Nexus has for it, and the one thing to do about it.
public sealed class ModRow : Observable
{
    readonly MainViewModel owner;
    readonly OffNexusMod? offNexus;
    ModMapping? linked;
    CheckResult? check;
    bool selected;
    Bitmap? icon;

    public ModRow(MainViewModel owner, InstalledMod mod, CheckResult? check, int backups, ModMapping? linked, OffNexusMod? offNexus)
    {
        (this.owner, Mod, this.check, Backups, this.linked, this.offNexus) = (owner, mod, check, backups, linked, offNexus);
        Action = new(() => owner.ActAsync(this), () => HasAction && !owner.IsBusy);
        Restore = new(() => owner.RestoreAsync(this), () => CanRestore && !owner.IsBusy);
        CheckThis = new(() => owner.CheckRowAsync(this), () => CanCheck && owner.CanCheckNow);
        Relink = new(() => owner.LinkAsync(this), () => CanLink && !owner.IsBusy);
        OpenPage = new(() => owner.OpenPage(this), () => PageUrl != null);
        MarkOffNexus = new(() => owner.MarkOffNexusAsync(this), () => !owner.IsBusy);
        MarkOnNexus = new(() => owner.MarkOnNexusAsync(this), () => IsOffNexus && !owner.IsBusy);
    }

    public ColumnLayout Layout => owner.Layout;
    public InstalledMod Mod { get; }
    public int Backups { get; }
    public string Id => Mod.Id;
    // Shown above the first row of a section.
    public string? Heading { get; set; }
    // The player said so. It is not checked.
    public bool IsOffNexus => offNexus != null;
    // Listed under Not managed on Nexus: also a mod without a known page. That one is still checked, which may find its page.
    public bool IsAside { get; set; }
    public bool BelongsAside => IsOffNexus || PageToOpen == null || Check?.Status == CheckStatus.NeedsLink;
    public Bitmap? Icon { get => icon; set => Set(ref icon, value); }
    public string Name => Mod.Mod.Name;
    public string Subtitle => Id + (!IsOffNexus && PageId is { } page ? $"  ·  Nexus {page}" : "") + (Mod.Mod.Enabled ? "" : "  ·  off");
    // A cosmetic pack has no version of its own; its linked file does.
    public string Installed => Mod.Mod.Version.Length > 0 ? Mod.Mod.Version : linked is { } file && file.ArchiveSha256 == Mod.Identity ? file.FileVersion : "";
    public string Source => Mod.Mod.Archive is { } archive ? Path.GetFileName(archive) : "Folder";
    // The link saved earlier counts too: nothing is checked yet when the manager has just started.
    public long? PageId => Check?.Mapping?.NexusModId ?? linked?.NexusModId ?? NexusLinks.ModIdOf(Mod.Mod.Url);
    // For looking at a page, the one a download's name suggests is good enough.
    public long? PageToOpen => PageId ?? NexusLinks.ModIdFromFileName(Mod.Mod.Archive) ?? NexusLinks.ModIdFromFolder(Mod.Mod.Folder);
    // The saved state is a file anyone can edit, so its address is looked at again.
    public string? PageUrl => IsOffNexus ? WebLinks.Of(offNexus!.Url) : PageToOpen is { } id ? NexusLinks.Page(id) : WebLinks.Of(Mod.Mod.Url);
    public string MarkLabel => IsOffNexus ? "Change page address" : BelongsAside ? "Add page address" : "Not managed on Nexus";
    public string OpenPageLabel => IsOffNexus || PageToOpen == null ? "Open mod page" : "Open Nexus page";

    public CheckResult? Check
    {
        get => check;
        set
        {
            check = value;
            linked = value?.Mapping ?? linked;
            Raise(""); // every property may differ
            Layout.Invalidate();
            RefreshCommands();
        }
    }

    // The same version text can be another file: authors replace files without raising the version.
    public string Available => Check is { Status: CheckStatus.UpdateAvailable, Target: { } target }
        ? target.Version == Installed ? target.Version + " (new file)" : target.Version : "";

    public bool CanLink => !IsOffNexus && (Mod.CanReplace || Mod.CanWatch);
    bool IsUnlinkedFolder => !IsOffNexus && Mod.CanWatch && linked == null && Check == null;

    public string Status => IsOffNexus ? "Not on Nexus" : !CanLink || IsUnlinkedFolder ? "Manual" : Check?.Status switch
    {
        null => "Not checked",
        CheckStatus.Current => "Current",
        CheckStatus.UpdateAvailable => Mod.CanWatch ? "New version" : "Update available",
        CheckStatus.ReviewFiles => "Review files",
        CheckStatus.NeedsLink => "Not linked",
        CheckStatus.ChooseFile => "Choose file",
        _ => "Could not check"
    };

    public string Detail => IsOffNexus ? PageUrl ?? "Not checked for updates."
        : IsUnlinkedFolder ? Mod.ManualReason + " Link its Nexus page to hear about new versions."
        : Check != null && Mod.CanWatch && HasNews ? Check.Detail + ". Install it with HellForge's Add mods."
        : Check != null && CanLink ? Check.Detail : Mod.ManualReason ?? "";
    // Nexus has a newer file. IsUpdate: the manager can install it.
    public bool HasNews => CanLink && Check?.Status == CheckStatus.UpdateAvailable;
    public bool IsUpdate => Mod.CanReplace && HasNews;
    public bool CanCheck => CanLink && (Mod.CanReplace || linked != null);
    public bool IsSelected { get => selected; set { if (Set(ref selected, value)) owner.SelectionChanged(); } }

    // Its page is all there is to offer.
    public bool OpensPage => BelongsAside && !CanLink && PageUrl != null;
    public bool HasAction => OpensPage || IsUnlinkedFolder || CanLink && Check?.Status is CheckStatus.UpdateAvailable or CheckStatus.ReviewFiles or CheckStatus.NeedsLink or CheckStatus.ChooseFile;
    public string ActionLabel => OpensPage ? "Open page" : Check?.Status switch
    {
        null when IsUnlinkedFolder => "Link page",
        CheckStatus.UpdateAvailable => Mod.CanWatch ? "Get it" : "Update",
        CheckStatus.ReviewFiles => "Review files",
        CheckStatus.NeedsLink => "Link page",
        CheckStatus.ChooseFile => "Choose file",
        _ => ""
    };
    public bool CanRestore => Mod.CanReplace && Backups > 0;

    public Command Action { get; }
    public Command Restore { get; }
    public Command Relink { get; }
    public Command CheckThis { get; }
    public Command OpenPage { get; }
    public Command MarkOffNexus { get; }
    public Command MarkOnNexus { get; }

    public void RefreshCommands()
    {
        foreach (var command in new[] { Action, Restore, Relink, OpenPage, CheckThis, MarkOffNexus, MarkOnNexus }) command.Refresh();
    }
}
