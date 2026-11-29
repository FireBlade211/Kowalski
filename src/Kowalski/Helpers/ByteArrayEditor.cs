using Be.Windows.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Text;
using System.Windows.Forms.Design;

namespace Kowalski.Helpers
{
    public class ByteArrayEditor : UITypeEditor
    {
        public override bool IsDropDownResizable => true;

        public override bool GetPaintValueSupported(ITypeDescriptorContext? context) => false;

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext? context)
            => UITypeEditorEditStyle.DropDown;

        public override object? EditValue(ITypeDescriptorContext? context, IServiceProvider provider, object? value)
        {
            if (provider?.GetService(typeof(IWindowsFormsEditorService)) is not IWindowsFormsEditorService edSvc)
                return value;

            var box = new HexBox();
            var prov = new DynamicByteProvider(value as byte[] ?? Array.Empty<byte>());
            
            box.ByteProvider = prov;
            box.SelectionBackColor = SystemColors.Highlight;
            box.SelectionForeColor = SystemColors.HighlightText;
            box.ForeColor = SystemColors.ControlText;
            box.BackColor = SystemColors.Window;

            box.Width = 300;
            box.Height = 92;
            box.VScrollBarVisible = true;

            edSvc.DropDownControl(box);

            return prov.Bytes.ToArray();
        }
    }
}
