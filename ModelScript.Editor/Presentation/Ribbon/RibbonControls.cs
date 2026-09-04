using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ModelScript.Presentation.Ribbon
{
    /// <summary>Text-first CAD ribbon with standard independent tabs.</summary>
    public sealed class Ribbon : TabControl
    {
        public static readonly DependencyProperty ApplicationButtonProperty = DependencyProperty.Register(
            nameof(ApplicationButton), typeof(RibbonApplicationButton), typeof(Ribbon), new PropertyMetadata(null));

        public RibbonApplicationButton ApplicationButton
        {
            get => (RibbonApplicationButton)GetValue(ApplicationButtonProperty);
            set => SetValue(ApplicationButtonProperty, value);
        }

        protected override bool IsItemItsOwnContainerOverride(object item) => item is RibbonTab;
        protected override DependencyObject GetContainerForItemOverride() => new RibbonTab();
    }

    public sealed class RibbonApplicationButton : Button
    {
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            nameof(Header), typeof(object), typeof(RibbonApplicationButton), new PropertyMetadata(null));

        public static readonly DependencyProperty ApplicationMenuProperty = DependencyProperty.Register(
            nameof(ApplicationMenu), typeof(RibbonApplicationMenu), typeof(RibbonApplicationButton), new PropertyMetadata(null));

        public object Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        public RibbonApplicationMenu ApplicationMenu
        {
            get => (RibbonApplicationMenu)GetValue(ApplicationMenuProperty);
            set => SetValue(ApplicationMenuProperty, value);
        }

        protected override void OnClick()
        {
            base.OnClick();
            if (ApplicationMenu == null) return;
            ApplicationMenu.PlacementTarget = this;
            ApplicationMenu.Placement = PlacementMode.Bottom;
            ApplicationMenu.IsOpen = true;
        }
    }

    public sealed class RibbonApplicationMenu : ContextMenu
    {
    }

    public sealed class RibbonTab : TabItem
    {
    }

    public sealed class RibbonGroupHost : ItemsControl
    {
    }

    public sealed class RibbonGroup : HeaderedItemsControl
    {
    }

    public sealed class RibbonButton : Button
    {
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            nameof(Header), typeof(object), typeof(RibbonButton), new PropertyMetadata(null));

        public object Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }
    }

    public sealed class RibbonToggleButton : ToggleButton
    {
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            nameof(Header), typeof(object), typeof(RibbonToggleButton), new PropertyMetadata(null));

        public object Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }
    }
}
