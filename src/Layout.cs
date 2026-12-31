using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace VolumeDesk
{
    internal sealed partial class Desk
    {
        private static readonly Color Navy = Color.FromArgb(19, 39, 52);
        private static readonly Color Teal = Color.FromArgb(0, 111, 105);
        private static readonly Color Muted = Color.FromArgb(75, 96, 109);
        private static readonly Color Mist = Color.FromArgb(235, 242, 244);

        private readonly ListBox drives = new ListBox();
        private readonly CheckBox showAll = new CheckBox { Text = "Show all drive letters", AutoSize = true };
        private readonly Button refresh = ButtonFor("Refresh volumes", Color.White, Color.FromArgb(43, 66, 80));
        private readonly Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 247 };
        private readonly TableLayoutPanel browser = Column(6, 4);
        private readonly Panel welcome = new Panel { Dock = DockStyle.Fill };
        private readonly Label welcomeTitle = Heading("", 23, Navy);
        private readonly Label welcomeText = new Label { AutoSize = true, ForeColor = Muted };
        private readonly Label title = Heading("", 22, Navy);
        private readonly Label details = new Label { AutoSize = true, ForeColor = Muted };
        private readonly Label location = new Label { AutoEllipsis = true, UseMnemonic = false };
        private readonly Label status = new Label { AutoEllipsis = true, UseMnemonic = false };
        private readonly Button import = ButtonFor("Copy to volume…", Color.White, Teal);
        private readonly Button export = ButtonFor("Copy to PC…", Navy, Mist);
        private readonly Button newFolder = ButtonFor("New folder…", Navy, Mist);
        private readonly Button up = ButtonFor("Up", Navy, Mist);
        private readonly Button cancel = ButtonFor("Cancel", Navy, Mist);
        private readonly ProgressBar progress = new ProgressBar { Width = 110, Height = 15, Visible = false };
        private readonly ListView files = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false,
            BorderStyle = BorderStyle.None, ForeColor = Navy, AccessibleName = "Folder contents"
        };

        private static TableLayoutPanel Column(int rows, int stretch)
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < rows; i++)
                panel.RowStyles.Add(i == stretch ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            return panel;
        }

        private static Label Heading(string text, float points, Color color)
        {
            return new Label
            {
                Text = text, ForeColor = color, UseMnemonic = false, AutoSize = true,
                Font = new Font("Segoe UI", points, FontStyle.Bold), Margin = new Padding(0, 3, 0, 6)
            };
        }

        private static Button ButtonFor(string text, Color ink, Color background)
        {
            var button = new Button
            {
                Text = text, ForeColor = ink, BackColor = background, FlatStyle = FlatStyle.Flat,
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12, 5, 12, 5), Margin = new Padding(0, 2, 9, 3), Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private static FlowLayoutPanel Row()
        {
            return new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, WrapContents = false, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty
            };
        }

        private void BuildLayout()
        {
            SuspendLayout();
            Text = "VolumeDesk";
            Icon = new Icon(typeof(Desk), "VolumeDesk.ico");
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1060, 652);
            MinimumSize = new Size(910, 510);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            BuildSidebar();
            BuildWelcome();
            BuildBrowser();
            Controls.Add(browser);
            Controls.Add(welcome);
            Controls.Add(sidebar);
            ResumeLayout(true);
        }

        private void BuildSidebar()
        {
            sidebar.Padding = new Padding(19, 22, 19, 18);
            sidebar.BackColor = Navy;
            sidebar.ForeColor = Color.White;
            var column = Column(7, 2);
            var brand = Row();
            brand.Controls.Add(new PictureBox
            {
                Width = 36, Height = 36, Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0, 3, 5, 0)
            });
            brand.Controls.Add(Heading("VolumeDesk", 16, Color.White));
            column.Controls.Add(brand, 0, 0);

            var heading = Heading("VOLUMES", 9, Color.FromArgb(139, 208, 200));
            heading.Margin = new Padding(0, 38, 0, 13);
            column.Controls.Add(heading, 0, 1);
            drives.AccessibleName = "Mounted volumes";
            drives.Dock = DockStyle.Fill;
            drives.IntegralHeight = false;
            drives.BackColor = Navy;
            drives.ForeColor = Color.White;
            drives.BorderStyle = BorderStyle.None;
            drives.HorizontalScrollbar = true;
            column.Controls.Add(drives, 0, 2);
            showAll.Margin = new Padding(2, 10, 0, 14);
            column.Controls.Add(showAll, 0, 3);
            refresh.Dock = DockStyle.Fill;
            refresh.Margin = new Padding(0, 0, 0, 9);
            column.Controls.Add(refresh, 0, 4);
            var guide = ButtonFor("Connection guide", Color.FromArgb(177, 232, 222), Navy);
            guide.Dock = DockStyle.Fill;
            guide.Margin = Padding.Empty;
            guide.Click += delegate { ShowGuide(); };
            column.Controls.Add(guide, 0, 5);
            var updates = ButtonFor("Check for Updates", Color.White, Navy);
            updates.Dock = DockStyle.Fill;
            updates.Click += delegate {
                try {
                    Process.Start(System.IO.Path.Combine(Application.StartupPath, "VolumeDesk.Update.exe"),
                        Process.GetCurrentProcess().Id.ToString());
                } catch (System.ComponentModel.Win32Exception) {
                    MessageBox.Show(this, "Reinstall the Windows release to restore the updater.", "Check for Updates");
                }
            };
            column.Controls.Add(updates, 0, 6);
            sidebar.Controls.Add(column);
        }

        private void BuildWelcome()
        {
            var content = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, MaximumSize = new Size(480, 0)
            };
            using (var bigIcon = new Icon(Icon, 64, 64))
            {
                content.Controls.Add(new PictureBox
                {
                    Image = bigIcon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Width = 64, Height = 64,
                    Margin = new Padding(4, 0, 0, 17)
                });
            }
            content.Controls.Add(welcomeTitle);
            welcomeText.Font = new Font("Segoe UI", 11);
            welcomeText.Margin = new Padding(4, 6, 0, 19);
            welcomeText.MaximumSize = new Size(446, 0);
            content.Controls.Add(welcomeText);
            var connect = ButtonFor("Connection guide", Color.White, Teal);
            connect.Margin = new Padding(4, 4, 0, 0);
            connect.Click += delegate { ShowGuide(); };
            content.Controls.Add(connect);
            welcome.Controls.Add(content);
            welcome.Layout += delegate
            {
                content.Left = Math.Max(20, (welcome.Width - content.Width) / 2);
                content.Top = Math.Max(18, (welcome.Height - content.Height) / 2 - 16);
            };
        }

        private void BuildBrowser()
        {
            browser.Padding = new Padding(26, 22, 26, 16);
            browser.Controls.Add(title, 0, 0);
            details.Margin = new Padding(4, 0, 3, 20);
            browser.Controls.Add(details, 0, 1);
            var actions = Row();
            actions.Controls.AddRange(new Control[] { import, export, newFolder });
            browser.Controls.Add(actions, 0, 2);

            var navigation = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2 };
            navigation.Margin = new Padding(0, 12, 0, 9);
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            navigation.Controls.Add(up, 0, 0);
            location.Dock = DockStyle.Fill;
            location.TextAlign = ContentAlignment.MiddleLeft;
            location.ForeColor = Navy;
            navigation.Controls.Add(location, 1, 0);
            browser.Controls.Add(navigation, 0, 3);

            files.Columns.Add("Name", 270);
            files.Columns.Add("Kind", 90);
            files.Columns.Add("Size", 100, HorizontalAlignment.Right);
            files.Columns.Add("Modified", 180);
            files.Resize += delegate
            {
                int fixedWidth = files.Columns[1].Width + files.Columns[2].Width + files.Columns[3].Width;
                files.Columns[0].Width = Math.Max(140, files.ClientSize.Width - fixedWidth - SystemInformation.VerticalScrollBarWidth);
            };
            browser.Controls.Add(files, 0, 4);

            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3 };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            status.Dock = DockStyle.Fill;
            status.MinimumSize = new Size(0, 42);
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.ForeColor = Muted;
            footer.Controls.Add(status, 0, 0);
            progress.Anchor = AnchorStyles.Left;
            footer.Controls.Add(progress, 1, 0);
            cancel.Visible = false;
            footer.Controls.Add(cancel, 2, 0);
            browser.Controls.Add(footer, 0, 5);
        }

        private Form Dialog(string caption, int width, int height)
        {
            return new Form
            {
                Text = caption, Font = Font, StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(width, height), AutoScaleDimensions = new SizeF(96, 96),
                AutoScaleMode = AutoScaleMode.Dpi, FormBorderStyle = FormBorderStyle.FixedDialog,
                BackColor = Color.White, ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false
            };
        }

        private string PromptForFolder()
        {
            using (var dialog = Dialog("New folder", 390, 146))
            {
                var name = new TextBox { Left = 18, Top = 43, Width = 354 };
                var create = new Button { Text = "Create", Bounds = new Rectangle(178, 91, 92, 34), DialogResult = DialogResult.OK };
                var close = new Button { Text = "Cancel", Bounds = new Rectangle(280, 91, 92, 34), DialogResult = DialogResult.Cancel };
                dialog.Controls.Add(new Label { Text = "Folder name", Left = 15, Top = 15, AutoSize = true });
                dialog.Controls.AddRange(new Control[] { name, create, close });
                dialog.AcceptButton = create;
                dialog.CancelButton = close;
                return dialog.ShowDialog(this) == DialogResult.OK ? name.Text : null;
            }
        }

        private void ShowGuide()
        {
            using (var dialog = Dialog("Connection guide", 532, 405))
            {
                var content = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill, Padding = new Padding(21), FlowDirection = FlowDirection.TopDown,
                    WrapContents = false, AutoScroll = true
                };
                content.Controls.Add(Heading("Connect a Mac volume", 18, Navy));
                content.Controls.Add(Paragraph("For an attached disk, install a Windows driver that supports your format. " +
                    "These commercial drivers are available separately."));
                content.Controls.Add(DriverLink("APFS for Windows", "https://www.paragon-software.com/home/apfs-windows/"));
                content.Controls.Add(DriverLink("HFS+ for Windows", "https://www.paragon-software.com/home/hfs-windows/"));
                content.Controls.Add(Paragraph("Assign a drive letter in the driver, then click Refresh volumes. " +
                    "If the driver reports a different format, select Show all drive letters."));
                content.Controls.Add(Paragraph("You can also share the folder from a Mac over SMB. " +
                    "Map the share to a Windows drive letter and select Show all drive letters."));
                var close = ButtonFor("Done", Color.White, Teal);
                close.DialogResult = DialogResult.OK;
                content.Controls.Add(close);
                dialog.CancelButton = close;
                dialog.Controls.Add(content);
                dialog.ShowDialog(this);
            }
        }

        private static Label Paragraph(string text)
        {
            return new Label
            {
                Text = text, ForeColor = Muted, AutoSize = true,
                MaximumSize = new Size(455, 0), Margin = new Padding(2, 9, 0, 9)
            };
        }

        private LinkLabel DriverLink(string name, string url)
        {
            var link = new LinkLabel
            {
                Text = name + " by Paragon Software", AutoSize = true,
                Margin = new Padding(2, 4, 0, 4), LinkColor = Teal
            };
            link.LinkClicked += delegate
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (Exception error) { ShowError(error); }
            };
            return link;
        }
    }
}
