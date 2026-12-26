# JedsDead's HellForge Download Manager

<!-- diataxis: how-to -->

A Windows app that checks your installed HellForge ZIPs for updates on Nexus Mods and installs the ones you approve.
HellForge still handles activation, load order, building and playing.

This is a fan-made tool, not an official [HellForge](https://github.com/SkyeShade/HellForge) or Nexus Mods product.

## Verify your download

Files on the [Releases](https://github.com/JaydiCodes/HellForgeDownloadManager/releases) page are built by GitHub from the
source in this repository, not on someone's PC. You can check that yours is one of them:

- **Origin:** with the [GitHub CLI](https://cli.github.com), run this on the ZIP or the EXE inside it. It fails if the file
  was changed after GitHub built it.

  ```text
  gh attestation verify HellForgeDownloadManager-<version>.zip --repo JaydiCodes/HellForgeDownloadManager
  ```

- **Hash:** run this in PowerShell and compare the result with the SHA-256 in the release notes.

  ```text
  Get-FileHash HellForgeDownloadManager-<version>.zip
  ```

- **Virus scan:** follow the VirusTotal links in the release notes, or search for the hash on
  [VirusTotal](https://www.virustotal.com).

[CodeQL](https://github.com/JaydiCodes/HellForgeDownloadManager/actions/workflows/codeql.yml) also checks the source for
known kinds of security flaws. These checks are evidence, not a guarantee that the app is free of faults.

## Update your mods

1. Start `HellForgeDownloadManager.exe` and choose your HellForge folder.
2. Select **Nexus account** and paste your personal API key. It is kept in Windows Credential Manager.
3. Select **Check all**.
4. Select **Update** on a mod, or **Update all**, and approve the listed files.
5. Without Nexus Premium, download each file in the browser page that opens. Then select **Choose downloaded ZIP**.

Close your HellForge session first. The list and updates wait until it has ended.

## Work with some mods only

Select rows as in Windows Explorer. The two buttons then name the selection, such as **Check 3 mods**.

| To | Do this |
|---|---|
| Select one mod | Click its row |
| Add or remove one | Hold Ctrl and click, or use its tick box |
| Select a range | Click the first, then hold Shift and click the last |
| Select by dragging | Press on a row or an empty place and drag. Hold Ctrl to keep the earlier selection |
| Select all, or none | Press Ctrl+A, or Esc |

To check one mod without selecting it, select **More**, then **Check for updates**.

## Mods that are not on Nexus

Mods without a known Nexus page are listed under **Not managed on Nexus**, at the end of the list. **Check all** still looks
for them on Nexus. When a check finds a mod's page, or you link it, the mod moves up to the others.

To set a mod aside yourself, so that it is not checked:

1. Select **More** on the mod, then **Not managed on Nexus**.
2. If the mod has a page elsewhere, paste its address. You can leave this empty.
3. Select **Move mod**.

**Open page** then opens the address you gave. To undo this, select **More**, then **Check on Nexus again**: an earlier
Nexus link is kept.

For a mod that is in the section already, the first step is **More**, then **Add page address**. That also stops its checks.

## What each status asks of you

| Status | What to do |
|---|---|
| Update available | The author linked a newer file to yours. Select **Update**. |
| Review files | The page changed, but no file is linked as your update. Choose a file, or stay on your version. |
| Choose file | Say which file on the page you installed. |
| Not linked | Paste the address of the mod's Nexus page. |
| New version | Select **Get it**, then install the download with HellForge's **Add mods**. |
| Manual | The manager can't update this mod. The row says why, and offers **Link page** where that helps. |
| Not on Nexus | You set this mod aside. Update it yourself, with HellForge's **Add mods**. |
| Could not check | Nexus did not answer, refused the key or reached its request limit. Nothing is known about updates. |

HellForge keeps cosmetic packs, `.rar` and `.7z` mods as folders, so the manager can't replace, back up or restore them.
Link a folder mod's Nexus page and a check tells you when it has a new version. Mods that come with HellForge
update with it.

## Stay within Nexus's request limit

Nexus Mods limits the requests your account can send, counted over all your mod managers.

- The manager asks Nexus only when you connect, check, link or update.
- It keeps each mod page for five minutes. A file published in that time shows up in a later check.
- It says so after a check when fewer than 100 requests are left.
- At the limit it stops, also after a restart, and says when to try again.

## Go back to an earlier version

Select **More**, then **Restore previous version**. The manager keeps every version it replaces.

If an update is interrupted, the manager checks the installed file when you open it again. It offers the backup when the
mod is missing.

## Check the storage used

Select **Storage** on the left to see how much space the manager uses and which versions of each mod it keeps.
Nothing is deleted automatically. To free space, select **Delete** on a version you no longer need.

## Where files are kept

Everything is in `%LocalAppData%\JDHDM\HellForgeDownloadManager`, separate for each installation: links, backups and
the log. The log leaves out keys and signed download links.

Earlier versions are in `installations\<installation>\backups\<mod>`, as the original ZIPs. **Open folder** on the
Storage page takes you there. Delete them on that page, so that the manager's list stays right.

## Build and test

You need the .NET 10 SDK. Run this in this folder to test the app and compile it into one EXE:

```text
powershell -ExecutionPolicy Bypass -File Build-Exe.ps1
```

Personal API keys are for private testing.
[API policy](https://help.nexusmods.com/article/114-api-acceptable-use-policy) asks.

## Make a release

1. Set `Version` in `Directory.Build.props`, then commit and push it.
2. Push a tag with the same version, such as `git tag v0.1.0` and `git push origin v0.1.0`.
3. When the [Release workflow](.github/workflows/release.yml) is done, download the ZIP from the draft release and try it.
4. Upload the ZIP and its EXE to VirusTotal, so that the links in the release notes work. Look into anything it reports.
5. Publish the draft. Share that same ZIP elsewhere, such as on Nexus Mods: a ZIP you build yourself won't verify.

## Licence

Copyright (C) 2026 JedsDead. This is free software under the GNU General Public License, version 3 ([LICENSE](LICENSE)),
without any warranty. The included libraries keep their own licences, in [package/licenses](package/licenses).
