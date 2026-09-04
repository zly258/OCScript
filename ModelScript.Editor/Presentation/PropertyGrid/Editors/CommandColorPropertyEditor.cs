using ModelScript.Presentation.Dialogs;
using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace ModelScript.Presentation.PropertyGrid.Editors
{
    public sealed class CommandColorPropertyEditor : UITypeEditor
    {
        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            string current = value?.ToString() ?? "#D9E2EC";
            ColorDialog dialog = new ColorDialog(ParseColor(current));
            Window owner = System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive)
                ?? System.Windows.Application.Current?.MainWindow;
            if (owner != null && !ReferenceEquals(owner, dialog)) dialog.Owner = owner;
            if (dialog.ShowDialog() != true) return value;
            Color color = dialog.SelectedColor;
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
        }
        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) => UITypeEditorEditStyle.Modal;
        private static Color ParseColor(string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && text.StartsWith('#'))
            {
                string hex = text.Substring(1);
                if (hex.Length == 6 && uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb)) return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            }
            return Color.FromRgb(176, 196, 222);
        }
    }
}
