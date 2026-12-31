# VolumeDesk

VolumeDesk is a Windows desktop app for browsing mounted APFS and HFS+ volumes. It lets you copy files in either direction, create folders and cancel a transfer in progress.

[![Latest release](https://img.shields.io/github/v/release/gavinforsberg/VolumeDesk)](https://github.com/gavinforsberg/VolumeDesk/releases/latest)
[![Build and tests](https://github.com/gavinforsberg/VolumeDesk/actions/workflows/windows.yml/badge.svg)](https://github.com/gavinforsberg/VolumeDesk/actions/workflows/windows.yml)
[![License](https://img.shields.io/badge/license-MIT-037c61)](LICENSE)
[![Platforms](https://img.shields.io/badge/platform-Windows%20x64-3167ed)](#install)

## Install

| VolumeDesk 0.2.0 | Download | Installation |
| --- | --- | --- |
| Windows 10 or 11 x64 | [Windows installer (.exe)](https://github.com/gavinforsberg/VolumeDesk/releases/download/v0.2.0/VolumeDesk-Windows-x64-Setup.exe) | With .NET Framework 4.8 or later installed, run Setup. Choose **Install**, then **Finish**. Open **VolumeDesk** from Start. |

**Windows updates** · Choose **Sidebar → Check for Updates** in VolumeDesk 0.2.0 or later. The app checks GitHub only on request. Confirm the download, then save your work and exit VolumeDesk when prompted. The updater verifies the signed release manifest and the download’s SHA-256 hash before starting Windows Setup. Older versions need a manual download first.

The installer is unsigned. Windows may show an unknown publisher prompt. [Release notes and checksums](https://github.com/gavinforsberg/VolumeDesk/releases/tag/v0.2.0)

To update, close VolumeDesk and run the newer installer. To remove it, open **Settings → Apps → Installed apps** and choose **Uninstall** for VolumeDesk.

Setup installs for your Windows account under `%LOCALAPPDATA%\Programs\VolumeDesk`. It runs offline and requires no administrator access.

## Connect a disk

**Directly attached Mac disks need a compatible Windows filesystem driver.** VolumeDesk works through Windows drive letters. The driver determines format support and whether Windows can write to a particular volume.

- For a USB or internal disk, install a suitable driver and mount the volume with a drive letter. [APFS for Windows](https://www.paragon-software.com/home/apfs-windows/) and [HFS+ for Windows](https://www.paragon-software.com/home/hfs-windows/) are commercial options from Paragon Software, licensed separately. Check the driver's support for your disk's encryption and other format features.
- For a disk attached to a Mac, share a folder over SMB and map the share to a drive letter on Windows. Grant the account write access on the Mac if you need to copy files to it.

Click **Refresh volumes**. Select **Show all drive letters** to see mapped drives and drivers that report another filesystem name. Choose the volume on the left. Keep the disk's existing format if Windows offers to initialize or format it.

## Transfer files

Double-click a folder to enter it and use **Up** to return. Choose **Copy to volume** to select files from your PC. To copy in the other direction, select one or more files on the volume and choose **Copy to PC**. **New folder** creates a directory in the current location.

VolumeDesk stages each file under a temporary name and moves it into place after closing the completed copy. A name conflict stops the batch and preserves the existing item. **Cancel** keeps the files that have already finished. Mount flags and folder permissions govern write access.

This version copies individual files' main data streams. Directory trees, symbolic links, resource forks, extended attributes, permissions and original timestamps are outside its transfer support.

## Development

See [Windows update signing](updates/README.md) before publishing a release.

### Build and test locally

Extract the source to a writable folder. Run the following commands from a Windows command prompt in the project root.

| Command | Result |
| --- | --- |
| `Build.cmd` | Uses the .NET Framework C# compiler to create `build\VolumeDesk.exe`. |
| `Build.cmd test` | Builds the app and runs file-transfer checks on temporary files. |
| `Build.cmd setup` | Runs the checks and uses [NSIS 3](https://nsis.sourceforge.io/Download) to create `dist\VolumeDesk-Windows-x64-Setup.exe`. |
| `Sandbox.cmd` | Launches the local build in Windows Sandbox, compiling it first if missing. |

Windows Sandbox requires virtualization and a supported Windows edition with the feature enabled. Its launcher maps `sandbox\app` read-only and disables networking and clipboard redirection. Choose **Show all drive letters** and use a disposable folder inside the sandbox to try the interface. Closing the sandbox discards its session.

The Windows workflow runs `tests\Setup.ps1` on a clean account. It checks installation, reinstall, Start menu registration, launch, removal and preservation of unrelated files. Testing physical Mac disks requires Windows with a suitable driver and attached media.

## License

VolumeDesk is available under the [MIT License](LICENSE).
