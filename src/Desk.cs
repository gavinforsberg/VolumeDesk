using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VolumeDesk
{
    internal sealed partial class Desk : Form
    {
        private List<Volume> volumes = new List<Volume>();
        private Volume active;
        private string folder;
        private CancellationTokenSource transfer;
        private int listing;
        private bool scanning;
        private bool ready;

        internal Desk()
        {
            BuildLayout();
            Shown += async delegate { await ScanAsync(); };
            FormClosing += OnClosing;
            refresh.Click += async delegate { await ScanAsync(); };
            showAll.CheckedChanged += delegate { FilterVolumes(active); };
            drives.SelectedIndexChanged += delegate { SelectVolume(drives.SelectedItem as Volume); };
            up.Click += async delegate
            {
                if (active != null && folder != active.Root)
                    await BrowseAsync(Directory.GetParent(folder).FullName);
            };
            files.ItemActivate += async delegate
            {
                if (files.SelectedItems.Count != 1) return;
                var child = files.SelectedItems[0].Tag as DirectoryInfo;
                if (child != null) await BrowseAsync(child.FullName);
            };
            files.SelectedIndexChanged += delegate { UpdateActions(); };
            import.Click += async delegate { await ImportAsync(); };
            export.Click += async delegate { await ExportAsync(); };
            newFolder.Click += async delegate { await CreateFolderAsync(); };
            cancel.Click += delegate { if (transfer != null) transfer.Cancel(); };
            SelectVolume(null);
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (transfer == null) return;
            e.Cancel = true;
            transfer.Cancel();
            status.Text = "Canceling transfer…";
        }

        private async Task ScanAsync()
        {
            Volume previous = active;
            scanning = true;
            sidebar.Enabled = false;
            SelectVolume(null);
            welcomeTitle.Text = "Looking for volumes…";
            welcomeText.Text = "Checking mounted drive letters.";
            try
            {
                volumes = await Task.Run(() => Volume.Scan());
                if (!IsDisposed) FilterVolumes(previous);
            }
            catch (Exception error)
            {
                if (IsDisposed) return;
                volumes.Clear();
                FilterVolumes(null);
                ShowError(error);
            }
            finally
            {
                scanning = false;
                if (!IsDisposed)
                {
                    sidebar.Enabled = true;
                    UpdateActions();
                }
            }
        }

        private void FilterVolumes(Volume previous)
        {
            var visible = volumes.Where(v => showAll.Checked || v.Apple).OrderByDescending(v => v.Apple).ToList();
            drives.BeginUpdate();
            drives.Items.Clear();
            foreach (var volume in visible) drives.Items.Add(volume);
            drives.EndUpdate();

            var selected = visible.FirstOrDefault(v => v.Matches(previous)) ?? visible.FirstOrDefault(v => v.Apple);
            if (selected != null) drives.SelectedItem = selected;
            else SelectVolume(null);
        }

        private async void SelectVolume(Volume volume)
        {
            listing++;
            active = volume;
            folder = null;
            ready = false;
            files.Items.Clear();
            browser.Visible = volume != null;
            welcome.Visible = volume == null;
            if (volume == null)
            {
                bool any = drives.Items.Count > 0;
                welcomeTitle.Text = any ? "Choose a volume" : "Connect a Mac volume";
                welcomeText.Text = any
                    ? "Select a drive on the left to browse its folders and copy files."
                    : "Mount an APFS or HFS+ disk with a Windows filesystem driver, then refresh the volume list.";
                UpdateActions();
                return;
            }

            title.Text = volume.Label;
            details.Text = volume.Format + "     ·     " + volume.Root +
                (volume.ReadOnly ? "     ·     Read-only" : "     ·     Mounted");
            await BrowseAsync(volume.Root);
        }

        private async Task BrowseAsync(string path)
        {
            int revision = ++listing;
            Volume volume = active;
            folder = path;
            ready = false;
            files.Items.Clear();
            location.Text = path;
            status.Text = "Reading folder…";
            UpdateActions();
            try
            {
                var rows = await Task.Run(() =>
                {
                    volume.Verify(false);
                    return new DirectoryInfo(path).EnumerateFileSystemInfos()
                        .OrderBy(entry => !(entry is DirectoryInfo))
                        .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
                        .Select(FileRow).ToArray();
                });
                // An earlier request may finish after the user switches drives.
                if (revision != listing || IsDisposed) return;
                files.BeginUpdate();
                try { files.Items.AddRange(rows); }
                finally { files.EndUpdate(); }
                ready = true;
                status.Text = rows.Length == 0 ? "This folder is empty." : rows.Length + (rows.Length == 1 ? " item" : " items");
            }
            catch (Exception error)
            {
                if (revision == listing && !IsDisposed) status.Text = error.Message;
            }
            if (!IsDisposed) UpdateActions();
        }

        private static ListViewItem FileRow(FileSystemInfo entry)
        {
            bool link = (entry.Attributes & FileAttributes.ReparsePoint) != 0;
            var file = entry as FileInfo;
            string kind = link ? "Link" : file == null ? "Folder" : "File";
            string size = file != null && !link ? FormatSize(file.Length) : "";
            return new ListViewItem(new[] { entry.Name, kind, size, entry.LastWriteTime.ToString("g") })
            {
                Tag = link ? null : entry
            };
        }

        private static string FormatSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB", "PB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return size.ToString(unit == 0 ? "0" : "0.#") + " " + units[unit];
        }

        private void UpdateActions()
        {
            bool idle = transfer == null && !scanning;
            bool canCopy = idle && ready && active != null;
            up.Enabled = idle && active != null && folder != null && folder != active.Root;
            import.Enabled = newFolder.Enabled = canCopy && !active.ReadOnly;
            export.Enabled = canCopy && files.SelectedItems.Count > 0 &&
                files.SelectedItems.Cast<ListViewItem>().All(item => item.Tag is FileInfo);
            files.Enabled = idle;
        }

        private async Task ImportAsync()
        {
            using (var dialog = new OpenFileDialog { Title = "Select files to copy to " + folder, Multiselect = true })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    await CopyAsync(dialog.FileNames, folder, true);
            }
        }

        private async Task ExportAsync()
        {
            string[] sources = files.SelectedItems.Cast<ListViewItem>()
                .Select(item => ((FileInfo)item.Tag).FullName).ToArray();
            using (var dialog = new FolderBrowserDialog { Description = "Choose a destination folder on your PC" })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    await CopyAsync(sources, dialog.SelectedPath, false);
            }
        }

        private async Task CopyAsync(string[] sources, string destination, bool writing)
        {
            Volume volume = active;
            transfer = new CancellationTokenSource();
            CancellationToken token = transfer.Token;
            sidebar.Enabled = false;
            progress.Visible = cancel.Visible = true;
            UpdateActions();
            int completed = 0;
            string result;
            try
            {
                IProgress<int> reporter = new Progress<int>(p => progress.Value = p);
                foreach (string source in sources)
                {
                    progress.Value = 0;
                    status.Text = (completed + 1) + " / " + sources.Length + "   " + Path.GetFileName(source);
                    await Task.Run(() =>
                    {
                        volume.Verify(writing);
                        Transfer.Copy(source, destination, token, reporter.Report);
                    }, token);
                    completed++;
                }
                result = "Copied " + completed + (completed == 1 ? " file." : " files.");
            }
            catch (OperationCanceledException)
            {
                result = "Canceled. Files copied: " + completed;
            }
            catch (Exception error)
            {
                result = "Transfer stopped. Files copied: " + completed;
                ShowError(error);
            }
            finally
            {
                transfer.Dispose();
                transfer = null;
                sidebar.Enabled = true;
                progress.Visible = cancel.Visible = false;
            }

            int revision = listing;
            if (writing)
            {
                revision++;
                await BrowseAsync(folder);
            }
            if (IsDisposed || revision != listing) return;
            if (ready) status.Text = result;
            UpdateActions();
        }

        private async Task CreateFolderAsync()
        {
            string name = PromptForFolder();
            if (name == null) return;
            try
            {
                active.NewFolder(folder, name);
                await BrowseAsync(folder);
            }
            catch (Exception error) { ShowError(error); }
        }

        private void ShowError(Exception error)
        {
            MessageBox.Show(this, error.Message, "VolumeDesk", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
