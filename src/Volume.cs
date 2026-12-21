using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace VolumeDesk
{
    internal sealed class Volume
    {
        private const uint FileReadOnlyVolume = 0x80000;
        private uint serial;

        internal string Root { get; private set; }
        internal string Label { get; private set; }
        internal string Format { get; private set; }
        internal bool ReadOnly { get; private set; }
        internal bool Apple
        {
            get { return Regex.IsMatch(Format, "APFS|HFS", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool GetVolumeInformation(string root, StringBuilder label, uint labelSize,
            out uint serialNumber, out uint maxName, out uint flags, StringBuilder format, uint formatSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateDirectory(string path, IntPtr security);

        internal static List<Volume> Scan()
        {
            var volumes = new List<Volume>();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                // An empty card reader or disconnected share should not hide the other drives.
                try
                {
                    if (drive.IsReady) volumes.Add(Read(drive.Name));
                }
                catch (Win32Exception) { }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return volumes;
        }

        private static Volume Read(string root)
        {
            var name = new StringBuilder(261);
            var format = new StringBuilder(261);
            uint number, maxName, flags;
            if (!GetVolumeInformation(root, name, 261, out number, out maxName, out flags, format, 261))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            return new Volume
            {
                Root = root,
                Label = name.Length == 0 ? "Unnamed volume" : name.ToString(),
                Format = format.ToString(),
                serial = number,
                ReadOnly = (flags & FileReadOnlyVolume) != 0
            };
        }

        internal bool Matches(Volume other)
        {
            return other != null && Root == other.Root && serial == other.serial &&
                String.Equals(Format, other.Format, StringComparison.OrdinalIgnoreCase);
        }

        internal void Verify(bool writing)
        {
            // Windows may have reused the same drive letter since the last scan.
            Volume current = Read(Root);
            if (!Matches(current))
                throw new IOException("The drive changed. Refresh the volumes and select it again.");
            if (writing && current.ReadOnly)
                throw new IOException("This volume is mounted read-only.");
        }

        internal void NewFolder(string parent, string name)
        {
            if (String.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.EndsWith(".") || name.EndsWith(" ") ||
                Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]) *(\.|$)", RegexOptions.IgnoreCase))
                throw new IOException("Enter a valid Windows folder name.");

            Verify(true);
            if (!CreateDirectory(Path.Combine(parent, name), IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        public override string ToString()
        {
            return Label + "  (" + Root.TrimEnd(Path.DirectorySeparatorChar) + ")";
        }
    }
}
