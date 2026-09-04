using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using System.Windows.Forms;

namespace ModelScript.Presentation.PropertyGrid.Editors
{
    public sealed class CommandColorPropertyEditor : UITypeEditor
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            string current = value?.ToString() ?? "#D9E2EC";
            using ColorDialog dialog = new ColorDialog
            {
                Color = ParseColor(current),
                FullOpen = true
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return value;

            Color color = dialog.Color;
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.Modal;

        private static Color ParseColor(string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && text.StartsWith('#'))
            {
                string hex = text.Substring(1);
                if (hex.Length == 6 && uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
                    return Color.FromArgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            }

            return Color.LightSteelBlue;
        }
    }
}
