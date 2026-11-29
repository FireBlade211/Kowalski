using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Kowalski.Properties;

namespace Kowalski.Dialogs
{
    public partial class SettingsDlg : Form
    {
        private bool _updateLock = false;

        public SettingsDlg()
        {
            InitializeComponent();

            _updateLock = true;

            comboBox1.SelectedIndex = Settings.Default.Theme;
            
            if (Settings.Default.MenuRenderMode == 2)
            {
                radioButton1.Checked = true;
                radioButton2.Checked = false;
            }
            else
            {
                radioButton1.Checked = false;
                radioButton2.Checked = true;
            }

            _updateLock = false;
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_updateLock) return;

            linkLabel1.Visible = true;
            Settings.Default.Theme = comboBox1.SelectedIndex;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            _noReload = true;
            Settings.Default.Save();
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Settings.Default.Save();
            Application.Restart();
        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {
            var mode = radioButton1.Checked ? ToolStripRenderMode.Professional : ToolStripRenderMode.System;

            Form1.Current.menuStrip1.RenderMode = Form1.Current.contextMenuStrip1.RenderMode
                = Form1.Current.toolStrip1.RenderMode = mode;

            Settings.Default.MenuRenderMode = (int)mode;
        }

        private bool _noReload = false;

        private void SettingsDlg_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (!_noReload)
            {
                Settings.Default.Reload();

                Form1.Current.menuStrip1.RenderMode = Form1.Current.contextMenuStrip1.RenderMode =
                    Form1.Current.toolStrip1.RenderMode = (ToolStripRenderMode)Settings.Default.MenuRenderMode;
            }
        }
    }
}
