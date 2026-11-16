# Using the manager

## The package list

Each row is one mod, tool or patch. The list shows the name, version, prerequisite and
state. Columns can be sorted by clicking the header.

## Downloading

Click **Download** on a row. The file is saved into the installer-packages folder; the
**Open** button in the toolbar opens that folder. A downloaded row offers **Redownload**.

If a download fails, the manager offers to open the download link in your browser. Save the
file into the installer-packages folder yourself and the row will pick it up.

## Installing

1. Select a row and click **Install**.
2. If the package has a wizard, follow it: choose the destination, review the
   requirements, pick components.
3. The console window shows progress. When it finishes, click **Finish**.

### What gets installed where

- A **full package** needs a vanilla X-Wing Alliance folder to copy from, then installs the
  mod on top of that copy.
- An **update or add-on** installs into the folder of the mod it depends on.
- A **patch** installs into the existing mod folder it patches.
- A **plain zip** (not a mod) is extracted into its own folder under the mod directory.
- A **standalone executable** is copied into its own folder and made executable.

Every install snapshots the files it changes into `<mod folder>/Backup/<timestamp>_<name>/`
unless the package turns backups off.

## Uninstalling

Delete the mod's folder under the mod directory. The vanilla directory is never touched by
a mod install.

## Checking a file

Rows with a published checksum offer **Check File Hash**. A mismatch means the download is
corrupt — download it again.

## Links

**Open** opens the mod's page; **Change Log** opens its changelog.
