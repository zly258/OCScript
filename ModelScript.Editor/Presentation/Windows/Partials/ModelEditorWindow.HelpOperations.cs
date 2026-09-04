using ModelScript.Presentation.Help;
using ModelScript.Presentation.Ribbon;
using System;
using System.Linq;
using System.Windows.Controls;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        protected override void OnContentRendered(EventArgs e)
        {
            base.OnContentRendered(e);
            EnsureHelpRibbonButton();
        }

        private void EnsureHelpRibbonButton()
        {
            if (RibbonGroupExamples == null)
                return;
            if (RibbonGroupExamples.Items.OfType<RibbonButton>().Any(button => Equals(button.Tag, "ModelScript.Help")))
                return;

            RibbonButton button = new RibbonButton
            {
                Tag = "ModelScript.Help",
            };
            button.SetResourceReference(RibbonButton.HeaderProperty, "Button_Help");
            button.Click += (sender, args) => OpenHelpWindow();
            RibbonGroupExamples.Items.Add(button);
        }

        private void OpenHelpWindow()
        {
            HelpWindow window = new HelpWindow { Owner = this };
            window.ShowDialog();
        }
    }
}
