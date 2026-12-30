# TConvert ![AppIcon](http://i.imgur.com/5WPwZ3W.png)

[![Latest Release](https://img.shields.io/github/release/trigger-death/TConvert.svg?style=flat&label=version)](https://github.com/trigger-death/TConvert/releases/latest)
[![Latest Release Date](https://img.shields.io/github/release-date-pre/trigger-death/TConvert.svg?style=flat&label=released)](https://github.com/trigger-death/TConvert/releases/latest)
[![Total Downloads](https://img.shields.io/github/downloads/trigger-death/TConvert/total.svg?style=flat)](https://github.com/trigger-death/TConvert/releases)
[![Creation Date](https://img.shields.io/badge/created-august%202017-A642FF.svg?style=flat)](https://github.com/trigger-death/TConvert/commit/81d10e01975c1974f73ee90089fa30d85e71370e)
[![Terraria Forums](https://img.shields.io/badge/terraria-forums-28A828.svg?style=flat)](https://forums.terraria.org/index.php?threads/61706/)
[![Discord](https://img.shields.io/discord/436949335947870238.svg?style=flat&logo=discord&label=chat&colorB=7389DC&link=https://discord.gg/vB7jUbY)](https://discord.gg/vB7jUbY)

A combination tool for managing Terraria content resources. Convert, extract, backup, and restore. The unofficial sequel to TExtract.

![Window Preview](https://i.imgur.com/oTuVrGQ.png)

### [Wiki](https://github.com/trigger-death/TConvert/wiki) | [Credits](https://github.com/trigger-death/TConvert/wiki/Credits) | [Image Album](https://imgur.com/a/QaoPd)

## About

* **Created By:** Robert Jordan
* **Version:** 1.0.2.1
* **Language:** C#, Avalonia UI (.NET 10)
* **Platforms:** Windows, Linux, macOS

## Modernization / Port Notes

The original .NET Framework 4.5.2 WPF project has been ported to modern .NET 10 and Avalonia UI so it runs on Linux (and Windows/macOS):

* **UI:** WPF replaced with Avalonia UI 11 (cross-platform XAML).
* **Imaging:** `System.Drawing` replaced with SkiaSharp for PNG/BMP/JPG decoding and PNG encoding.
* **Settings:** `System.Configuration` user settings replaced with JSON at `~/.config/TConvert/settings.json` (or `$XDG_CONFIG_HOME/TConvert/settings.json` / `%APPDATA%\TConvert\settings.json`). Override the directory with `TCONVERT_CONFIG_DIR`.
* **FFmpeg:** On Windows the embedded `ffmpeg.exe` is extracted and used as before. On Linux/macOS the system `ffmpeg` from `PATH` is used (or set `TCONVERT_FFMPEG` to an executable path).
* **XNB compression:** Writing compressed XNB images uses Windows-only `xcompress32.dll`. On Linux/macOS images are written as valid **uncompressed** XNB files automatically; extraction supports both compressed and uncompressed XNB files (managed LZX decoder). The "Compress Images" option is disabled on non-Windows platforms.
* **Terraria locator:** Windows registry lookup is skipped on Linux; common Steam/Flatpak paths and environment variables are checked instead.
* **Threading:** `Thread.Abort()` was replaced with cooperative cancellation.
* **CLI:** The same executable is both the GUI and the command line tool. On Linux/headless sessions the command line automatically falls back to console progress output; `-C` / `--Console` forces console mode.

## Requirements for Running

* [.NET 10 Runtime / SDK](https://dotnet.microsoft.com/download)
* **Linux:** `ffmpeg` on `PATH` is needed for non-WAV audio conversion and xWMA wave bank tracks (`sudo pacman -S ffmpeg` / `sudo apt install ffmpeg`)
* An X11 or Wayland (XWayland) session for the GUI

## Building from Source

```bash
dotnet build TConvert/TConvert.csproj -c Release
dotnet run --project TConvert/TConvert.csproj -- --help
```

Run tests:

```bash
dotnet test TConvert.Tests/TConvert.Tests.csproj
```

Run the GUI (no arguments):

```bash
dotnet run --project TConvert/TConvert.csproj
# or after publish:
dotnet publish TConvert/TConvert.csproj -c Release -o publish
./publish/TConvert
```

## CLI Reference

Passing any argument runs TConvert as a command line tool. Running without
arguments starts the Avalonia GUI. On Linux/headless sessions progress output
automatically falls back to the console; `-C` / `--Console` forces console mode.

### Options

| Option | Description |
| --- | --- |
| `-e`, `--extract` | Extract `.xnb` (image/sound/font) and `.xwb` (wave bank) files. |
| `-c`, `--convert` | Convert images (`.png`, `.bmp`, `.jpg`) and audio files into `.xnb`. |
| `-b`, `--backup` | Copy the input folder tree to the output folder. |
| `-r`, `--restore` | Restore files from a backup folder (skips unchanged files). |
| `-x`, `--script` | Run a TConvert XML script. |
| `-i`, `--input <paths...>` | Input file or folder path(s). Can be repeated or given multiple paths. |
| `-o`, `--output <paths...>` | Output file or folder path(s). Must match the number of input paths if specified. |
| `-C`, `--Console` | Use console progress output instead of a GUI progress window. |
| `-s`, `--silent` | Produce no console output. |
| `-a`, `--auto-close` | Auto-close the progress window when finished. |
| `-k`, `--keep-open` | Keep the progress window open when finished. |
| `-ic`, `--compress` | Compress output images (Windows only; Linux/macOS writes uncompressed XNB). |
| `-dc`, `--dont-compress` | Do not compress output images (default on Linux/macOS). |
| `-pr`, `--premult` | Premultiply RGB by alpha when converting images to XNB. |
| `-dp`, `--dont-premult` | Do not premultiply alpha when converting images to XNB. |
| `-h`, `--help` | Show help information. |

Exit code is `0` on success and `1` when arguments or validation fail.

### Examples

```bash
# Extract a single XNB file to PNG
./publish/TConvert -C -e -i Content/Images/Tiles_0.xnb -o /tmp/Tiles_0.png

# Extract an entire folder tree
./publish/TConvert -C -e -i Content -o /tmp/extracted

# Extract several folders to separate output folders
./publish/TConvert -C -e \
  -i Content/Images Content/Fonts Content/Sounds \
  -o /tmp/extracted/Images /tmp/extracted/Fonts /tmp/extracted/Sounds

# Extract a wave bank: tracks are written into the directory of the output path
./publish/TConvert -C -e -i "Content/Wave Bank.xwb" -o /tmp/music/track.wav

# Convert images and sounds back to XNB
./publish/TConvert -C -c -i /tmp/extracted -o Content

# Backup and restore a content folder
./publish/TConvert -C -b -i Content -o /tmp/content-backup
./publish/TConvert -C -r -i /tmp/content-backup -o Content

# Run a TConvert script (script path can follow -x or -i)
./publish/TConvert -C -x script.xml
./publish/TConvert -C -x -i script.xml
```

### Script XML example

```xml
<TConvertScript>
  <Folder Path="extracted">
    <Output Path="Content"/>
    <File Path="Images/Tiles_0.png">
      <Out Path="Images/Tiles_0.xnb"/>
    </File>
  </Folder>
</TConvertScript>
```

Relative paths in scripts are resolved from the script file's directory. The
`Compress` and `Premultiply` elements/attributes can be used to override the
corresponding conversion settings per folder or file.

## Features
* Extract image, sound, and font resources from Terraria's Xnb files, and extract songs from Terraria's Xwb wave bank.
* Convert images and sounds back into Xnb format and copy them to the content directory.
* Backup and restore your content folder for when you need to remove changes. (Glorified file copier)
* Run scripts that give more control over where files go when they are converted or extracted.
* Drop files into the window to automatically process them.
* Command line support for use with terminals, shells, or command prompts.

## About Xnb Format

Everything I learned about the Xnb format in order to read sprite fonts was gotten from the [documentation available on this page](http://xbox.create.msdn.com/en-us/sample/xnb_format). [Here's a mirror](http://www.mediafire.com/file/pf5dqw5dmup1msa/XNA_XNB_Format.zip) if that link ever goes down like old Microsoft links usually do.
