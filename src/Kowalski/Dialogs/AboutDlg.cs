using FireBlade.WinInteropUtils;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;

namespace Kowalski.Dialogs
{
    public partial class AboutDlg : Form
    {
        public AboutDlg()
        {
            InitializeComponent();

            var version = Assembly.GetExecutingAssembly().GetName().Version;

            if (version != null)
                headingControl1.Text = $"Kowalski v{version.Major}.{version.Minor}";

            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
            UpdateTheme();
        }

        private void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.Color)
            {
                UpdateTheme();
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            base.OnHandleDestroyed(e);
            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
        }

        private void UpdateTheme()
        {
            var theme = Application.ColorMode;
            if (theme == SystemColorMode.System)
                theme = Application.SystemColorMode;

            var color = theme == SystemColorMode.Dark ? SystemColors.ControlText : SystemColors.Highlight;

            linkLabel1.LinkColor = color;
            linkLabel2.LinkColor = color;
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LICENSE");

            if (File.Exists(path))
            {
                unsafe
                {
                    fixed (char* szPath = path, cl = "txtfilelegacy")
                    {
                        OPENASINFO info = new OPENASINFO();
                        info.pcszFile = new PCWSTR(szPath);
                        info.pcszClass = new PCWSTR(cl);
                        info.oaifInFlags = OPEN_AS_INFO_FLAGS.OAIF_HIDE_REGISTRATION | OPEN_AS_INFO_FLAGS.OAIF_EXEC;

                        PInvoke.SHOpenWithDialog(new HWND(Handle), info);
                    }
                }
            }
            else
                MessageBox.Show($"The license file could not be found.\n\n{Path.GetFullPath(path)}",
                    null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(new ProcessStartInfo
            {
                UseShellExecute = true,
                FileName = "https://github.com/FireBlade211/Kowalski"
            });
        }
    }
}
