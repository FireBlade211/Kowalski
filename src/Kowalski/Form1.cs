using Claunia.PropertyList;
using FireBlade.UtilityToolkit.Helpers;
using FireBlade.WinInteropUtils;
using FireBlade.WinInteropUtils.ComponentObjectModel;
using FireBlade.WinInteropUtils.Memory;
using Kowalski.Dialogs;
using Kowalski.Helpers;
using Kowalski.Properties;
using System.ComponentModel;
using System.Drawing.Printing;
using System.Globalization;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Text.Json;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.Shell.Common;

namespace Kowalski
{
    public partial class Form1 : Form
    {
        public static Form1 Current { get; private set; } = null!;

        public Form1()
        {
            InitializeComponent();
            UpdateClipboardButtons();
            Current = this;

            try
            {
                menuStrip1.RenderMode = contextMenuStrip1.RenderMode = toolStrip1.RenderMode =
                    (ToolStripRenderMode)Settings.Default.MenuRenderMode;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, null, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void whatsThisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var wnd = Window.FromHandle(Handle);
            wnd?.SendMessage(PInvoke.WM_SYSCOMMAND, PInvoke.SC_CONTEXTHELP, 0);
        }

        private void ShowHelp(string caption, HelpEventArgs e)
        {
            e.Handled = true;
            Help.ShowPopup(this, caption, e.MousePos);
        }

        private void treeView1_HelpRequested(object sender, HelpEventArgs hlpevent)
        {
            ShowHelp("Shows the tree of dictionaries in the property list.", hlpevent);
        }

        private NSObject? _doc;
        private string? _fileName;
        private bool _modified = false;

        private void openToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (PromptSave())
            {
                HResult hr = COM.Initialize();
                if (Macros.Succeeded(hr))
                {
                    try
                    {
                        using (ComSmartPointer<IFileOpenDialog> ptr = new ComSmartPointer<IFileOpenDialog>(
                            new Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7"),
                            null,
                            COM.CreateInstanceContext.InprocServer))
                        {
                            var dlg = ptr.Interface;

                            unsafe
                            {
                                using (MemoryString strPlistName = new MemoryString("Property List files (*.plist)"))
                                using (MemoryString strPlistSpec = new MemoryString("*.plist"))
                                using (MemoryString strAllName = new MemoryString("All files"))
                                using (MemoryString strAllSpec = new MemoryString("*.*"))
                                {
                                    var specs = new COMDLG_FILTERSPEC[]
                                    {
                                    new() {
                                        pszName = new PCWSTR((char*)strPlistName.Pointer),
                                        pszSpec = new PCWSTR((char*)strPlistSpec.Pointer),
                                    },
                                    new() {
                                        pszName = new PCWSTR((char*)strAllName.Pointer),
                                        pszSpec = new PCWSTR((char*)strAllSpec.Pointer),
                                    }
                                    };

                                    dlg.SetFileTypes(new ReadOnlySpan<COMDLG_FILTERSPEC>(specs));
                                }
                            }

                            hr = dlg.GetOptions(out FILEOPENDIALOGOPTIONS options).Value;

                            if (Macros.Succeeded(hr))
                                dlg.SetOptions(options | FILEOPENDIALOGOPTIONS.FOS_FORCEFILESYSTEM);

                            using (ComSmartPointer<IFileDialogCustomize> ptrCustomize = new ComSmartPointer<IFileDialogCustomize>(
                                COM.QueryInterface<IFileOpenDialog, IFileDialogCustomize>(dlg)))
                            {
                                var customize = ptrCustomize.Interface;

                                unsafe
                                {
                                    using (MemoryString strGroupName = new MemoryString("Format:"))
                                    {
                                        customize.StartVisualGroup(1001, new PCWSTR((char*)strGroupName.Pointer));
                                    }

                                    customize.AddComboBox(1002);

                                    using (MemoryString strAuto = new MemoryString("Auto-detect"))
                                    using (MemoryString strBinary = new MemoryString("Binary"))
                                    using (MemoryString strXml = new MemoryString("XML"))
                                    using (MemoryString strAscii = new MemoryString("ASCII"))
                                    {
                                        customize.AddControlItem(1002, 1003, new PCWSTR((char*)strAuto.Pointer));
                                        customize.AddControlItem(1002, 1004, new PCWSTR((char*)strBinary.Pointer));
                                        customize.AddControlItem(1002, 1005, new PCWSTR((char*)strXml.Pointer));
                                        customize.AddControlItem(1002, 1006, new PCWSTR((char*)strAscii.Pointer));
                                    }

                                    customize.SetSelectedControlItem(1002, 1003);
                                    customize.EndVisualGroup();
                                }
                            }

                            hr = dlg.Show(new HWND(Handle)).Value;

                            if (Macros.Succeeded(hr))
                            {
                                hr = dlg.GetResult(out IShellItem psi).Value;

                                if (Macros.Succeeded(hr))
                                {
                                    try
                                    {
                                        hr = psi.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out PWSTR pszName).Value;

                                        if (Macros.Succeeded(hr))
                                        {
                                            try
                                            {
                                                using (ComSmartPointer<IFileDialogCustomize> ptrCustomize =
                                                    new ComSmartPointer<IFileDialogCustomize>(
                                                        COM.QueryInterface<IFileOpenDialog, IFileDialogCustomize>(dlg)))
                                                {
                                                    var customize = ptrCustomize.Interface;
                                                    PropertyListParser.PropertyListFormat fmt = PropertyListParser.PropertyListFormat.Auto;

                                                    hr = customize.GetSelectedControlItem(1002, out uint idItem).Value;
                                                    if (Macros.Succeeded(hr))
                                                        fmt = idItem switch
                                                        {
                                                            1003 => PropertyListParser.PropertyListFormat.Auto,
                                                            1004 => PropertyListParser.PropertyListFormat.Binary,
                                                            1005 => PropertyListParser.PropertyListFormat.Xml,
                                                            1006 => PropertyListParser.PropertyListFormat.Ascii,
                                                            _ => PropertyListParser.PropertyListFormat.Auto
                                                        };

                                                    unsafe
                                                    {
                                                        _doc = PropertyListParser.Parse(new string(pszName.Value), fmt);

                                                        treeView1.BeginUpdate();
                                                        LoadTreeView();

                                                        treeView1.Nodes[0].Expand();
                                                        treeView1.EndUpdate();

                                                        _fileName = new string(pszName.Value);
                                                        _modified = false;
                                                        UpdateTitle();

                                                        treeView1_AfterSelect(treeView1, new TreeViewEventArgs(treeView1.Nodes[0]));
                                                    }
                                                }
                                            }
#if DEBUG
                                            catch
                                            {
                                                throw;
#else
                                            catch (Exception ex)
                                            {

                                                MessageBox.Show("Whoops, Kowalski has encountered an error while parsing this" +
                                                    " property list file.\n\n" + ex.Message, null, MessageBoxButtons.OK,
                                                    MessageBoxIcon.Error);
#endif
                                            }
                                            finally
                                            {
                                                unsafe
                                                {
                                                    Marshal.FreeCoTaskMem((nint)pszName.Value);
                                                }
                                            }
                                        }
                                    }
                                    finally
                                    {
                                        Marshal.ReleaseComObject(psi);
                                    }
                                }
                            }
                        }
                    }
                    finally
                    {
                        COM.Uninitialize();
                    }
                }
            }
        }

        private void LoadTreeView()
        {
            treeView1.Nodes[0].Nodes.Clear();
            treeView1.Nodes[0].Tag = _doc;

            if (_doc is NSDictionary d)
                LoadTreeDict(d, treeView1.Nodes[0]);
            else if (_doc is NSArray a)
                LoadTreeArray(a, treeView1.Nodes[0]);
            else if (_doc is NSSet s)
                LoadTreeSet(s, treeView1.Nodes[0]);

            //
            // Set the icon.
            //

            if (_doc is NSDictionary)
                treeView1.Nodes[0].ImageIndex = 1;
            else
                treeView1.Nodes[0].ImageIndex = 0;

            treeView1.Nodes[0].SelectedImageIndex = treeView1.Nodes[0].ImageIndex;
        }

        private void LoadTreeDict(NSDictionary dict, TreeNode parent)
        {
            foreach (var kvp in dict)
            {
                var node = new TreeNode
                {
                    Text = kvp.Key,
                    Tag = kvp.Value
                };

                if (kvp.Value is NSDictionary d)
                {
                    LoadTreeDict(d, node);

                    node.ImageIndex = 1;
                    node.SelectedImageIndex = 1;

                    parent.Nodes.Add(node);
                }
                else if (kvp.Value is NSArray a)
                {
                    LoadTreeArray(a, node);
                    parent.Nodes.Add(node);
                }
                else if (kvp.Value is NSSet s)
                {
                    LoadTreeSet(s, node);
                    parent.Nodes.Add(node);
                }
            }
        }

        private void LoadTreeArray(NSArray array, TreeNode parent)
        {
            foreach (var obj in array)
            {
                var node = new TreeNode
                {
                    Text = obj.ToObject().ToString(),
                    Tag = obj
                };

                if (obj is NSDictionary dict)
                {
                    node.Text = "(dictionary)";
                    node.ImageIndex = 1;
                    node.SelectedImageIndex = 1;

                    LoadTreeDict(dict, node);
                    parent.Nodes.Add(node);
                }
                else if (obj is NSArray arr)
                {
                    node.Text = "(array)";
                    LoadTreeArray(arr, node);

                    parent.Nodes.Add(node);
                }
                else if (obj is NSSet s)
                {
                    node.Text = "(set)";
                    LoadTreeSet(s, node);

                    parent.Nodes.Add(node);
                }
            }
        }

        private void LoadTreeSet(NSSet set, TreeNode parent)
        {
            foreach (var obj in set.Cast<NSObject>())
            {
                var node = new TreeNode
                {
                    Text = obj.ToObject().ToString(),
                    Tag = obj
                };

                if (obj is NSDictionary dict)
                {
                    node.Text = "(dictionary)";
                    node.ImageIndex = 1;
                    node.SelectedImageIndex = 1;

                    LoadTreeDict(dict, node);
                    parent.Nodes.Add(node);
                }
                else if (obj is NSArray arr)
                {
                    node.Text = "(array)";
                    LoadTreeArray(arr, node);

                    parent.Nodes.Add(node);
                }
                else if (obj is NSSet s)
                {
                    node.Text = "(set)";
                    LoadTreeSet(s, node);

                    parent.Nodes.Add(node);
                }
            }
        }

        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node?.Tag is NSDictionary dict)
                propertyGrid1.SelectedObject = new PListDictObjectDescriptor(dict);
            else
                propertyGrid1.SelectedObject = null;

            valueToolStripMenuItem.Enabled = toolStripMenuItem12.Enabled = e.Node?.Tag is NSDictionary;
            UpdateClipboardButtons();
        }

        private string UpdateTitle()
        {
            string title = (Path.GetFileName(_fileName) ?? "Untitled") + (_modified ? "*" : string.Empty) + " - Kowalski";
            Text = title;
            return title;
        }

        private void newToolStripButton_Click(object sender, EventArgs e)
        {
            var createButton = new TaskDialogButton("Create");

            var page = new TaskDialogPage
            {
                Heading = "New Property List",
                Caption = "New",
                Text = "To create a new property list, please choose the type of root element:",
                RadioButtons =
                {
                    new TaskDialogRadioButton
                    {
                        Text = "Dictionary",
                        Checked = true,
                        Enabled = true,
                        Tag = "dict"
                    },
                    new TaskDialogRadioButton
                    {
                        Text = "Array",
                        Enabled = true,
                        Tag = "array"
                    },
                    new TaskDialogRadioButton
                    {
                        Text = "Set",
                        Enabled = true,
                        Tag = "set"
                    }
                },
                Buttons = [createButton, TaskDialogButton.Cancel],
                SizeToContent = true
            };

            if (TaskDialog.ShowDialog(this, page) == createButton)
            {
                treeView1.Nodes[0].Nodes.Clear();

                _doc = null;
                _fileName = null;
                _modified = false;

                UpdateTitle();

                switch (page.RadioButtons.First(x => x.Checked).Tag?.ToString()?.ToLowerInvariant())
                {
                    case "dict":
                        _doc = new NSDictionary();
                        break;
                    case "array":
                        _doc = new NSArray();
                        break;
                    case "set":
                        _doc = new NSSet();
                        break;
                }

                LoadTreeView();
            }
        }

        private void propertyGrid1_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            if (!_modified)
            {
                _modified = true;
                UpdateTitle();
            }
        }

        private void propertyGrid1_HelpRequested(object sender, HelpEventArgs hlpevent)
        {
            ShowHelp("Shows the properties in the currently selected dictionary (excluding arrays, dictionaries, and sets).", hlpevent);
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void printToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            printDialog1.AllowSelection = treeView1.SelectedNode != null;

            if (printDialog1.ShowDialog() == DialogResult.OK)
                printDocument1.Print();
        }

        private void printPreviewToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            printPreviewDialog1.ShowDialog();
        }

        private void pageSetupToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            pageSetupDialog1.ShowDialog();
        }

        private const int _depthFontSizeMax = 64;
        private const int _depthFontSizeIncrement = 6;
        private const int _minimumFontSize = 8;
        private const int _depthIndent = 12;

        private Queue<(string Text, int Depth)> _printQueue = new();

        private string? _pendingText;
        private int _pendingDepth;

        private void printDocument1_BeginPrint(object sender, PrintEventArgs e)
        {
            _printQueue.Clear();
            _pendingText = null;

            if (printDocument1.PrinterSettings.PrintRange == PrintRange.Selection)
            {
                if (treeView1.SelectedNode != null)
                    AddPrintNode(treeView1.SelectedNode, 0);
            }
            else
            {
                foreach (TreeNode node in treeView1.Nodes)
                    AddPrintNode(node, 0);
            }
        }

        private void AddPrintNode(TreeNode node, int depth)
        {
            // Add the node itself.
            _printQueue.Enqueue((node.Text, depth));

            // Add any associated dictionary entries.
            if (node.Tag is NSDictionary dict)
            {
                foreach (var kvp in dict)
                {
                    _printQueue.Enqueue((kvp.Key, depth + 1));
                    _printQueue.Enqueue((kvp.Value?.ToObject().ToString() ?? string.Empty, depth + 2));
                }
            }

            // Recursively add children in their natural order.
            foreach (TreeNode child in node.Nodes)
                AddPrintNode(child, depth + 1);
        }

        private void printDocument1_PrintPage(object sender, PrintPageEventArgs e)
        {
            if (e.Graphics is null) return;

            Graphics g = e.Graphics;

            float y = e.MarginBounds.Top;

            e.HasMorePages = false;

            while (true)
            {
                // Get the next text to print.
                if (_pendingText == null)
                {
                    if (!_printQueue.TryDequeue(out var item))
                        break;

                    _pendingText = item.Text;
                    _pendingDepth = item.Depth;
                }

                int fontSize = Math.Max(
                    _minimumFontSize,
                    _depthFontSizeMax - (_depthFontSizeIncrement * _pendingDepth));

                using Font f = new Font(
                    FontFamily.GenericSansSerif,
                    fontSize,
                    GraphicsUnit.Point);

                float x = e.MarginBounds.Left + (_pendingDepth * _depthIndent);
                float width = e.MarginBounds.Right - x;
                float height = e.MarginBounds.Bottom - y;

                // No remaining space? Continue on another page.
                if (height <= 0)
                {
                    e.HasMorePages = true;
                    return;
                }

                RectangleF bounds = new RectangleF(x, y, width, height);

                // Measure only what fits in the remaining page area.
                SizeF size = g.MeasureString(
                    _pendingText,
                    f,
                    bounds.Size,
                    StringFormat.GenericTypographic,
                    out int charactersOnPage,
                    out int linesPerPage);

                if (charactersOnPage <= 0)
                {
                    e.HasMorePages = true;
                    return;
                }

                // Draw the portion that fits.
                g.DrawString(
                    _pendingText,
                    f,
                    Brushes.Black,
                    bounds,
                    StringFormat.GenericTypographic);

                y += size.Height;

                // Preserve the remainder for the next page.
                if (charactersOnPage < _pendingText.Length)
                {
                    _pendingText = _pendingText.Substring(charactersOnPage);
                    e.HasMorePages = true;
                    return;
                }

                // This text is completely printed.
                _pendingText = null;
            }
        }

        private void settingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var dlg = new SettingsDlg();
            dlg.ShowDialog();
        }

        private void stringToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var dict = treeView1.SelectedNode?.Tag as NSDictionary;

            if (dict != null)
            {
                var dlg = new InsertItemDialog();

                dlg.Text = $"Insert" +
                    $" {CultureInfo.CurrentUICulture.TextInfo.ToTitleCase((sender as ToolStripMenuItem)?.Text?.TrimEnd('.').Replace("&", null)
                    ?? string.Empty)}" +
                    $" Value";
                dlg.textBox1.AutoCompleteCustomSource.AddRange(dict.Keys.ToArray());

                var result = dlg.ShowDialog();

                if (result == DialogResult.OK)
                {
                    NSObject? obj = ((ToolStripMenuItem)sender).Name switch
                    {
                        nameof(stringToolStripMenuItem) or nameof(toolStripMenuItem13) => new NSString(string.Empty),
                        nameof(integerToolStripMenuItem) or nameof(toolStripMenuItem14) => new NSNumber(0),
                        nameof(realNumberToolStripMenuItem) or nameof(toolStripMenuItem15) => new NSNumber(0.0d),
                        nameof(booleanToolStripMenuItem) or nameof(toolStripMenuItem16) => new NSNumber(false),
                        nameof(dateToolStripMenuItem) or nameof(toolStripMenuItem17) => new NSDate(DateTime.Today),
                        nameof(binaryDataToolStripMenuItem) or nameof(toolStripMenuItem18) => new NSData([]),
                        nameof(uIDToolStripMenuItem) or nameof(toolStripMenuItem19) => new UID(0),
                        _ => null
                    };

                    if (obj != null)
                    {
                        dict[dlg.textBox1.Text] = obj;

                        _modified = true;
                        UpdateTitle();

                        if (propertyGrid1.SelectedObject != null)
                        {
                            TypeDescriptor.Refresh(propertyGrid1.SelectedObject);

                            foreach (var item in propertyGrid1.EnumGridItems())
                            {
                                if (item.Label?.Equals(dlg.textBox1.Text, StringComparison.Ordinal) == true)
                                {
                                    propertyGrid1.SelectedGridItem = item;
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }

        private bool _lastActiveTree = true;

        private void dictionaryToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (treeView1.SelectedNode != null)
            {
                var parent = treeView1.SelectedNode.Tag as NSObject ?? _doc;

                bool success = true;
                string key = string.Empty;

                if (parent is NSDictionary)
                {
                    var dlg = new InsertItemDialog();

                    dlg.Text = $"Insert" +
                        $" {CultureInfo.CurrentUICulture.TextInfo.ToTitleCase((sender as ToolStripMenuItem)?.Text?.TrimEnd('.').Replace("&", null)
                        ?? string.Empty)}";
                    dlg.textBox1.AutoCompleteCustomSource.AddRange(treeView1.SelectedNode.Nodes.EnumTreeStrings().ToArray());

                    success = dlg.ShowDialog() == DialogResult.OK;
                    key = dlg.textBox1.Text;
                }

                if (success)
                {
                    NSObject? obj = ((ToolStripMenuItem)sender).Name switch
                    {
                        nameof(dictionaryToolStripMenuItem) or nameof(toolStripMenuItem9) => new NSDictionary(),
                        nameof(arrayToolStripMenuItem) or nameof(toolStripMenuItem10) => new NSArray(),
                        nameof(setToolStripMenuItem) or nameof(toolStripMenuItem11) => new NSSet(),
                        _ => null
                    };

                    if (obj != null)
                    {
                        if (parent is NSDictionary dict)
                            dict[key] = obj;
                        else if (parent is NSArray arr)
                            arr.Add(obj);
                        else if (parent is NSSet set)
                            set.AddObject(obj);

                        var node = new TreeNode
                        {
                            Text = key.IsNotNullOrEmpty() ? key : obj switch
                            {
                                NSDictionary => "(dictionary)",
                                NSArray => "(array)",
                                NSSet => "(set)",
                                _ => "(unknown)"
                            },
                            Tag = obj,
                            ImageIndex = obj is NSDictionary ? 1 : 0
                        };

                        node.SelectedImageIndex = node.ImageIndex;

                        treeView1.SelectedNode.Nodes.Add(node);
                        treeView1.SelectedNode = node;

                        _modified = true;
                        UpdateTitle();
                    }
                }
            }
        }

        private void treeView1_Enter(object sender, EventArgs e)
        {
            _lastActiveTree = true;
            UpdateClipboardButtons(true);
        }

        private void propertyGrid1_Enter(object sender, EventArgs e)
        {
            _lastActiveTree = false;
            UpdateClipboardButtons(true);
        }

        private void UpdateClipboardButtons(bool updatePaste = false)
        {
            bool copyActive = false;

            if (_lastActiveTree)
                copyActive = treeView1.SelectedNode != null && treeView1.SelectedNode?.Tag != _doc;
            else
                copyActive = propertyGrid1.SelectedGridItem != null;

            copyToolStripButton.Enabled = copyToolStripMenuItem.Enabled
                = cutToolStripButton.Enabled = cutToolStripMenuItem.Enabled
                = deleteToolStripMenuItem.Enabled = deleteToolStripButton.Enabled
                = toolStripMenuItem3.Enabled = toolStripMenuItem4.Enabled
                = toolStripMenuItem7.Enabled = copyActive;

            if (updatePaste)
                pasteToolStripButton.Enabled = pasteToolStripMenuItem.Enabled = toolStripMenuItem5.Enabled =
                    Clipboard.ContainsData(ClipboardHelper.DictFormatName) || Clipboard.ContainsData(ClipboardHelper.ArrayFormatName)
                    || Clipboard.ContainsData(ClipboardHelper.SetFormatName) || Clipboard.ContainsData(ClipboardHelper.PropFormatName);
        }

        private void Form1_Activated(object sender, EventArgs e)
        {
            UpdateClipboardButtons(true);
        }

        private void DoCopy()
        {
            ClipboardHelper.ClipboardData[]? obj = null;
            string? fmt = null;

            if (_lastActiveTree)
            {
                if (treeView1.SelectedNode?.Tag is NSObject o)
                {
                    var dict = treeView1.SelectedNode?.Parent?.Tag as NSDictionary;

                    string? key = dict?
                        .Keys
                        .FirstOrDefault(k => Equals(dict.ObjectForKey(k), o));

                    obj =
                    [
                        new()
                        {
                            Key   = key != null ? key : string.Empty,
                            Value = o.ToObject()
                        }
                    ];
                    fmt = treeView1.SelectedNode?.Tag switch
                    {
                        NSDictionary => ClipboardHelper.DictFormatName,
                        NSArray => ClipboardHelper.ArrayFormatName,
                        NSSet => ClipboardHelper.SetFormatName,
                        _ => null
                    };
                }
            }
            else if (propertyGrid1.SelectedGridItem != null)
            {
                fmt = ClipboardHelper.PropFormatName;
                obj =
                [
                    new()
                    {
                        Key = propertyGrid1.SelectedGridItem.Label!,
                        Value = propertyGrid1.SelectedGridItem.Value!
                    }
                ];
            }

            if (obj != null && fmt != null)
            {
                var data = new DataObject();
                data.SetText(obj.FirstOrDefault().ToString() ?? string.Empty);
                data.SetDataAsJson(fmt, obj);

                try
                {
                    Clipboard.SetDataObject(data, true);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, null, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void DoDelete()
        {
            if (_lastActiveTree)
            {
                if (treeView1.SelectedNode?.Tag == _doc) return;
                if (treeView1.SelectedNode?.Tag is NSObject ns)
                {
                    NSObject? parent = treeView1.SelectedNode.Parent?.Tag as NSObject;
                    treeView1.SelectedNode.Parent?.Nodes.Remove(treeView1.SelectedNode);

                    if (parent != null)
                    {
                        if (parent is NSDictionary d)
                        {
                            string? key = d.Keys.FirstOrDefault(k => Equals(d.ObjectForKey(k), ns));

                            if (key != null)
                                d.Remove(key);
                        }
                        else if (parent is NSSet s)
                            s.RemoveObject(ns);
                        else if (parent is NSArray a)
                            a.Remove(ns);
                    }
                }
            }
            else
            {
                string key = propertyGrid1.SelectedGridItem?.Label ?? string.Empty;
                if (treeView1.SelectedNode?.Tag is NSDictionary dict)
                {
                    dict.Remove(key);
                    TypeDescriptor.Refresh(propertyGrid1.SelectedObject!);
                }
            }
        }

        private void cutToolStripButton_Click(object sender, EventArgs e)
        {
            DoCopy();
            DoDelete();
            UpdateClipboardButtons(true);
        }

        private void copyToolStripButton_Click(object sender, EventArgs e)
        {
            DoCopy();
            UpdateClipboardButtons(true);
        }

        private void pasteToolStripButton_Click(object sender, EventArgs e)
        {
            if (Clipboard.TryGetData(ClipboardHelper.PropFormatName, ClipboardHelper.ResolveType<ClipboardHelper.ClipboardData[]>,
                out ClipboardHelper.ClipboardData[]? prop) && prop != null)
            {
                if (treeView1.SelectedNode?.Tag is NSDictionary dict)
                {
                    foreach (var item in prop)
                        if (item.Value is JsonElement element)
                            dict[item.Key] = NSObject.Wrap(element.ToObject());
                        else
                            dict[item.Key] = NSObject.Wrap(item.Value);

                    TypeDescriptor.Refresh(propertyGrid1.SelectedObject!);
                    treeView1.SelectedNode?.Expand();

                    if (prop.Any())
                    {
                        foreach (var item in propertyGrid1.EnumGridItems())
                        {
                            if (item.Label?.Equals(prop[0].Key, StringComparison.Ordinal) == true)
                            {
                                propertyGrid1.SelectedGridItem = item;
                                break;
                            }
                        }
                    }
                }
            }

            if (Clipboard.TryGetData(ClipboardHelper.DictFormatName, ClipboardHelper.ResolveType<ClipboardHelper.ClipboardData[]>,
                out ClipboardHelper.ClipboardData[]? dicts) && dicts != null)
            {
                if (treeView1.SelectedNode != null)
                {
                    foreach (var dict in dicts.Where(x => x.Value is (NSDictionary or JsonElement)).Select(x =>
                    {
                        if (x.Value is JsonElement el)
                            return new ClipboardHelper.ClipboardData
                            {
                                Key = x.Key,
                                Value = el.ToObject()!
                            };

                        return x;
                    }))
                    {
                        if (dict.Value is null) continue;

                        if (treeView1.SelectedNode.Tag is NSDictionary dp)
                        {
                            if (!string.IsNullOrEmpty(dict.Key))
                                dp[dict.Key] = dict.Value is NSDictionary d ? d : NSObject.Wrap(dict.Value);
                            else
                            {
                                var dlg = new InsertItemDialog();
                                dlg.Text = "Paste Dictionary";
                                dlg.textBox1.AutoCompleteCustomSource.AddRange(dp.Keys.ToArray());

                                var result = dlg.ShowDialog();

                                if (result == DialogResult.OK)
                                    dp[dlg.textBox1.Text] = dict.Value is NSDictionary d ? d : NSObject.Wrap(dict.Value);
                            }
                        }
                        else if (treeView1.SelectedNode.Tag is NSArray array)
                        {
                            if (dict.Value is NSObject ns)
                                array.Add(ns);
                            else
                                array.Add(NSObject.Wrap(dict.Value));
                        }
                        else if (treeView1.SelectedNode.Tag is NSSet set)
                        {
                            if (dict.Value is NSObject ns)
                                set.AddObject(ns);
                            else
                                set.AddObject(NSObject.Wrap(dict.Value));
                        }
                    }

                    if (treeView1.SelectedNode.Tag is NSDictionary dt)
                    {
                        treeView1.SelectedNode.Nodes.Clear();
                        LoadTreeDict(dt, treeView1.SelectedNode);
                    }
                    else if (treeView1.SelectedNode.Tag is NSArray a)
                    {
                        treeView1.SelectedNode.Nodes.Clear();
                        LoadTreeArray(a, treeView1.SelectedNode);
                    }
                    else if (treeView1.SelectedNode.Tag is NSSet s)
                    {
                        treeView1.SelectedNode.Nodes.Clear();
                        LoadTreeSet(s, treeView1.SelectedNode);
                    }

                    treeView1.SelectedNode?.Expand();
                }
            }
        }

        private void deleteToolStripButton_Click(object sender, EventArgs e)
        {
            bool result = false;

            if ((!_lastActiveTree) && propertyGrid1.SelectedGridItem != null)
                result = MessageBox.Show("Are you sure you want to delete this property? This cannot be undone.",
                "Delete", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) == DialogResult.Yes;
            else if (treeView1.SelectedNode?.Tag is NSDictionary)
                result = MessageBox.Show("Are you sure you want to delete this dictionary? This cannot be undone.",
                    "Delete", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.Yes;
            else if (treeView1.SelectedNode?.Tag is NSArray)
                result = MessageBox.Show("Are you sure you want to delete this array? This cannot be undone.",
                    "Delete", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.Yes;
            else if (treeView1.SelectedNode?.Tag is NSSet)
                result = MessageBox.Show("Are you sure you want to delete this set? This cannot be undone.",
                    "Delete", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) == DialogResult.Yes;

            if (result)
                DoDelete();
        }

        private void propertyGrid1_SelectedGridItemChanged(object sender, SelectedGridItemChangedEventArgs e)
        {
            UpdateClipboardButtons();
        }

        private bool _xmlIndent = true;

        private void DoSaveAs()
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            HResult hr = COM.Initialize();
            if (Macros.Succeeded(hr))
            {
                try
                {
                    using (ComSmartPointer<IFileSaveDialog> ptr = new ComSmartPointer<IFileSaveDialog>(
                        new Guid("C0B4E2F3-BA21-4773-8DBA-335EC946EB8B"),
                        null,
                        COM.CreateInstanceContext.InprocServer))
                    {
                        var dlg = ptr.Interface;
                        var events = new FileSaveDialogEvents();

                        bool advised = dlg.Advise(events, out uint cookie).Succeeded;

                        unsafe
                        {
                            using (MemoryString strPlistName = new MemoryString("Property List files (*.plist)"))
                            using (MemoryString strPlistSpec = new MemoryString("*.plist"))
                            using (MemoryString strAllName = new MemoryString("All files"))
                            using (MemoryString strAllSpec = new MemoryString("*.*"))
                            {
                                var specs = new COMDLG_FILTERSPEC[]
                                {
                                    new() {
                                        pszName = new PCWSTR((char*)strPlistName.Pointer),
                                        pszSpec = new PCWSTR((char*)strPlistSpec.Pointer),
                                    },
                                    new() {
                                        pszName = new PCWSTR((char*)strAllName.Pointer),
                                        pszSpec = new PCWSTR((char*)strAllSpec.Pointer),
                                    }
                                };

                                dlg.SetFileTypes(new ReadOnlySpan<COMDLG_FILTERSPEC>(specs));
                            }
                        }

                        hr = dlg.GetOptions(out FILEOPENDIALOGOPTIONS options).Value;

                        if (Macros.Succeeded(hr))
                            dlg.SetOptions(options | FILEOPENDIALOGOPTIONS.FOS_FORCEFILESYSTEM);

                        using (ComSmartPointer<IFileDialogCustomize> ptrCustomize = new ComSmartPointer<IFileDialogCustomize>(
                            COM.QueryInterface<IFileSaveDialog, IFileDialogCustomize>(dlg)))
                        {
                            var customize = ptrCustomize.Interface;

                            unsafe
                            {
                                using (MemoryString strGroupName = new MemoryString("Format:"))
                                {
                                    customize.StartVisualGroup(1001, new PCWSTR((char*)strGroupName.Pointer));
                                }

                                customize.AddComboBox(1002);

                                using (MemoryString strBinary = new MemoryString("Binary"))
                                using (MemoryString strXml = new MemoryString("XML"))
                                using (MemoryString strXmlCompact = new MemoryString("Compact XML"))
                                using (MemoryString strAscii = new MemoryString("ASCII"))
                                using (MemoryString strAsciiStep = new MemoryString("GNU STEP ASCII"))
                                {
                                    customize.AddControlItem(1002, 1004, new PCWSTR((char*)strBinary.Pointer));
                                    customize.AddControlItem(1002, 1005, new PCWSTR((char*)strXml.Pointer));
                                    customize.AddControlItem(1002, 1008, new PCWSTR((char*)strXmlCompact.Pointer));
                                    customize.AddControlItem(1002, 1006, new PCWSTR((char*)strAscii.Pointer));
                                    customize.AddControlItem(1002, 1007, new PCWSTR((char*)strAsciiStep.Pointer));
                                }

                                customize.SetSelectedControlItem(1002, _doc?.Format switch
                                {
                                    PropertyListParser.PropertyListFormat.Binary => 1004,
                                    PropertyListParser.PropertyListFormat.Ascii when _stepAscii => 1007,
                                    PropertyListParser.PropertyListFormat.Ascii => 1006,
                                    PropertyListParser.PropertyListFormat.Xml when _doc?.IsCompactXML == true => 1008,
                                    PropertyListParser.PropertyListFormat.Xml => 1005,
                                    _ => 1003
                                });

                                customize.EndVisualGroup();

                                using (MemoryString strIndent = new MemoryString("Indent"))
                                {
                                    customize.AddCheckButton(1009, new PCWSTR((char*)strIndent.Pointer), _xmlIndent);
                                    customize.SetControlState(1009, _doc?.Format == PropertyListParser.PropertyListFormat.Xml
                                        ? CDCONTROLSTATEF.CDCS_ENABLEDVISIBLE : CDCONTROLSTATEF.CDCS_INACTIVE);
                                }

                                customize.MakeProminent(1001);
                            }
                        }

                        hr = dlg.Show(new HWND(Handle)).Value;

                        if (Macros.Succeeded(hr))
                        {
                            hr = dlg.GetResult(out IShellItem psi).Value;

                            if (Macros.Succeeded(hr))
                            {
                                try
                                {
                                    hr = psi.GetDisplayName(SIGDN.SIGDN_FILESYSPATH, out PWSTR pszName).Value;

                                    if (Macros.Succeeded(hr))
                                    {

                                        try
                                        {
                                            using (ComSmartPointer<IFileDialogCustomize> ptrCustomize = new ComSmartPointer<IFileDialogCustomize>(
    COM.QueryInterface<IFileSaveDialog, IFileDialogCustomize>(dlg)))
                                            {
                                                var customize = ptrCustomize.Interface;

                                                PropertyListParser.PropertyListFormat fmt = PropertyListParser.PropertyListFormat.Xml;
                                                bool compact = false;
                                                BOOL indent = false;

                                                customize.GetCheckButtonState(1009, out indent);

                                                hr = customize.GetSelectedControlItem(1002, out uint idItem).Value;
                                                if (Macros.Succeeded(hr))
                                                {
                                                    fmt = idItem switch
                                                    {
                                                        1004 => PropertyListParser.PropertyListFormat.Binary,
                                                        1005 or 1008 => PropertyListParser.PropertyListFormat.Xml,
                                                        1006 or 1007 => PropertyListParser.PropertyListFormat.Ascii,
                                                        _ => PropertyListParser.PropertyListFormat.Xml
                                                    };

                                                    if (idItem == 1008)
                                                        compact = true;
                                                    else if (idItem == 1007)
                                                        _stepAscii = true;
                                                    else
                                                        _stepAscii = false;
                                                }

                                                _xmlIndent = indent;

                                                unsafe
                                                {
                                                    _fileName = new string(pszName);
                                                    _modified = false;
                                                }

                                                switch (fmt)
                                                {
                                                    case PropertyListParser.PropertyListFormat.Xml:
                                                        string xml = _doc!.ToXmlPropertyList(compact);

                                                        if (!_xmlIndent)
                                                            xml = StringHelper.RemoveXmlIndentation(xml);

                                                        File.WriteAllText(_fileName, xml, new UTF8Encoding(true));
                                                        break;
                                                    case PropertyListParser.PropertyListFormat.Binary:
                                                        PropertyListParser.SaveAsBinary(_doc, new FileInfo(_fileName));
                                                        break;
                                                    case PropertyListParser.PropertyListFormat.Ascii when (_doc is NSArray a) && _stepAscii:
                                                        PropertyListParser.SaveAsGnuStepASCII(a, new FileInfo(_fileName));
                                                        break;
                                                    case PropertyListParser.PropertyListFormat.Ascii when _doc is NSArray arr:
                                                        PropertyListParser.SaveAsASCII(arr, new FileInfo(_fileName));
                                                        break;
                                                    default:
                                                        MessageBox.Show("Could not save in this format.", "Save As", MessageBoxButtons.OK,
                                                            MessageBoxIcon.Warning);
                                                        _modified = true;
                                                        break;
                                                }

                                                UpdateTitle();
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            MessageBox.Show("Whoops, Kowalski has encountered an error while saving this" +
                                                " property list file.\n\n" + ex.Message, null, MessageBoxButtons.OK,
                                                MessageBoxIcon.Error);
                                        }
                                        finally
                                        {
                                            unsafe
                                            {
                                                Marshal.FreeCoTaskMem((nint)pszName.Value);
                                            }
                                        }
                                    }
                                }
                                finally
                                {
                                    Marshal.ReleaseComObject(psi);
                                }
                            }
                        }

                        if (advised)
                            dlg.Unadvise(cookie);
                    }
                }
                finally
                {
                    COM.Uninitialize();
                }
            }
        }

        private bool _stepAscii = false;

        private void DoSave()
        {
            if (_doc is null)
            {
                MessageBox.Show("There is no property list open. Use the New command to create a new property list, or the Open command" +
                    " to open an existing one.", null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_fileName is null)
                DoSaveAs();
            else
            {
                try
                {
                    switch (_doc.Format)
                    {
                        case PropertyListParser.PropertyListFormat.Xml:
                            string xml = _doc.ToXmlPropertyList(_doc.IsCompactXML);

                            if (!_xmlIndent)
                                xml = StringHelper.RemoveXmlIndentation(xml);

                            File.WriteAllText(_fileName, xml, new UTF8Encoding(true));
                            break;
                        case PropertyListParser.PropertyListFormat.Binary:
                            PropertyListParser.SaveAsBinary(_doc, new FileInfo(_fileName));
                            break;
                        case PropertyListParser.PropertyListFormat.Ascii when (_doc is NSArray a) && _stepAscii:
                            PropertyListParser.SaveAsGnuStepASCII(a, new FileInfo(_fileName));
                            break;
                        case PropertyListParser.PropertyListFormat.Ascii when _doc is NSArray arr:
                            PropertyListParser.SaveAsASCII(arr, new FileInfo(_fileName));
                            break;
                        default:
                            DoSaveAs();
                            break;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, null, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private bool PromptSave()
        {
            if (_modified)
            {
                TaskDialogButton btnCancel = TaskDialogButton.Cancel;
                TaskDialogButton btnSave = new("&Save");
                TaskDialogButton btnDontSave = new("Do&n't save");

                var page = new TaskDialogPage
                {
                    Caption = "Kowalski",
                    Heading = $"Do you want to save changes to {Path.GetFileName(_fileName) ?? "Untitled"}?",
                    Buttons =
                    {
                        btnCancel,
                        btnSave,
                        btnDontSave
                    }
                };

                TaskDialogButton result = TaskDialog.ShowDialog(this, page);

                if (result == btnSave)
                {
                    DoSave();

                    return true;
                }
                else if (result == btnCancel)
                    return false;
            }

            return true;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = !PromptSave();
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoSave();
        }

        private void saveAsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoSaveAs();
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var dlg = new AboutDlg();
            dlg.ShowDialog();
        }

        private void Form1_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            {
                e.Effect = DragDropEffects.Copy;
                e.Message = "Open";
            }
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            var path = ((string[]?)e.Data?.GetData(DataFormats.FileDrop))?.FirstOrDefault();
            if (path != null)
            {
                if (PromptSave())
                {
                    unsafe
                    {
                        _doc = PropertyListParser.Parse(path);

                        treeView1.BeginUpdate();
                        LoadTreeView();

                        treeView1.Nodes[0].Expand();
                        treeView1.EndUpdate();

                        _fileName = path;
                        _modified = false;
                        UpdateTitle();

                        treeView1_AfterSelect(treeView1, new TreeViewEventArgs(treeView1.Nodes[0]));
                    }
                }
            }
        }
    }
}
