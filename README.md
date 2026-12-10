# MP3 Gain & Convert

A Windows program to analyze and normalize the volume of music files (ReplayGain, lossless for MP3 with
`mp3gain.exe`) and to convert them between formats with ffmpeg (MP3, AAC, M4A, Opus, OGG, WMA, FLAC, WAV) —
including extracting the audio of video files, which are never modified.

It is a VB.NET (.NET 10, Windows Forms) port of the **MP3Gain GUI 1.3.4** by Glen Sawyer, with many new features.
Detailed documentation (Portuguese): [LEIA-ME.md](LEIA-ME.md).

## Download

Get the installer from **[Releases](https://github.com/Rehvlor/MP3Gain-VBNET/releases/latest)**:
`MP3GainConvert-Setup-x.y.z.exe` (digitally signed).

- Requires the **.NET 10 Desktop Runtime** (the installer tells you and opens the download page if it is missing).
- **ffmpeg is not included.** Download it from https://ffmpeg.org/download.html (Windows builds) and put `ffmpeg.exe`
  directly in the program folder (next to `MP3GainConvert.exe`) or in its `ffmpeg\bin` folder: it is found automatically.
- The program checks this repository for new versions when it starts and can update itself; the digital signature
  of the downloaded installer is checked before it runs.

## Building

- Visual Studio 2026 / .NET 10 SDK: open `MP3Gain.slnx`.
- `.\build-release.ps1` builds the program and the Inno Setup 6 installer (`dist\`), signing them when a local
  certificate is configured (see the script).
- Releases are built, signed and published by GitHub Actions (`.github/workflows/release.yml`) when a `vX.Y.Z` tag is pushed.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by
[SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Rehvlor](https://github.com/Rehvlor)
- Approvers: [Rehvlor](https://github.com/Rehvlor)

Only the program (`MP3GainConvert.exe`, `MP3GainConvert.dll`) and its installer built from this repository by
GitHub Actions are signed. Third-party files shipped with it (`mp3gain.exe`, the .NET and Vortice libraries) keep
their own signatures, or none.

## Privacy policy

This program will not transfer any information to other networked systems unless specifically requested by the
user or the person installing or operating it, except:

- **Update check:** when it starts (and with *Help → Check for updates...*), it asks the GitHub API
  (`api.github.com`) for the latest release of this repository. No personal data is sent.
- **"Clean up names"** (off by default; it asks for confirmation when turned on): the names of the files and folders
  being converted are sent to Google Translate (and, if it refuses, to MyMemory) to be translated into English.

## License

GNU Lesser General Public License v2.1 ([LICENSE](LICENSE)), as the original MP3Gain.
`mp3gain.exe` is part of the MP3Gain project (LGPL). Icons: Material Symbols (Google), Apache 2.0.
