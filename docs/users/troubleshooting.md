# Troubleshooting

## "Not a valid X-Wing: Alliance directory"

The folder check needs all of these, case-insensitively:

```
XWingAlliance.exe
Strings.txt
Fronttxt.txt
Specdesc.txt
Shiplist.txt
FlightModels/Spacecraft0.lst
FlightModels/Equipment0.lst
```

If the game is there but the check fails, the install is probably not patched to 2.02 —
run `xwaupd202.exe` first.

## "Incorrect game version"

The exe reports a product version other than `2.02.00`. Update the game, then try again.

## Hash mismatch

The download does not match the mod list, so the app will not install it. It is usually corrupt
or truncated. Delete the file from the installer-packages folder and download it again. If it keeps failing, use the offered browser download link.

## Download fails behind a proxy

The manager uses the system proxy where possible. If it cannot connect, download the file
manually into the installer-packages folder (**Open** in the toolbar) — the row will use it.

## innoextract not found

Install it and make sure it is on your `PATH`:

```bash
innoextract --version
```

On Windows, adding the folder to `PATH` needs a restart of the app.

## Files not found on Linux/macOS after install

Files are looked up case-insensitively, so `XWINGALLIANCE.EXE` and `XwingAlliance.exe` both
resolve. If a mod writes a *new* file with different case than the game expects, that is a
package problem — report it to the package author.

## Steam install warning

Installing inside the Steam folder risks Steam overwriting modded files. The wizard warns
and offers to continue; creating a copy outside Steam is the safer choice (the destination
page has a **Copy...** button).

## The manager froze during startup

The file-size lookup for each package runs in the background; if the list appears empty,
the network round-trip is still in flight. It completes without blocking the window.
