using FireBlade.WinInteropUtils;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace Kowalski.Controls
{
    public class HeadingControl : Control
    {
        public HeadingControl()
        {
            SetStyle(ControlStyles.UserPaint, true);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        private float EpxToPt(float epx) => epx * 0.75f;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var actualColorMode = Application.ColorMode;

            if (actualColorMode == SystemColorMode.System)
                actualColorMode = Application.SystemColorMode;

            if (actualColorMode == SystemColorMode.Classic)
            {
                var wnd = Window.FromHandle(Handle);
                if (wnd != null)
                {
                    using (VisualStyle vs = VisualStyle.OpenThemeData(wnd, "TEXTSTYLE"))
                    {
                        vs.DrawThemeText(e.Graphics, 1, 0, Text, -1, ThemeTextOptions.AlignLeft | ThemeTextOptions.AlignMiddle
                            | ThemeTextOptions.SingleLine | ThemeTextOptions.NoPrefix, ClientRectangle);
                    }
                }
            }
            else
            {
                Font? f = null;

                if (FontFamily.Families.Any(x => x.Name.Equals("Segoe UI Variable Display Semib")))
                    f = new Font("Segoe UI Variable Display Semib", EpxToPt(28));
                else
                    f = new Font(SystemFonts.DefaultFont.FontFamily, 24, FontStyle.Bold);
                
                using var font = f;
                e.Graphics.DrawString(Text, font, SystemBrushes.ControlText, ClientRectangle, new StringFormat
                {
                    LineAlignment = StringAlignment.Center
                });
            }
        }
    }
}
