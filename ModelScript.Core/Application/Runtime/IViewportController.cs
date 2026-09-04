namespace ModelScript.Application.Runtime
{
    public enum ViewportVisualStyle
    {
        ShadedWithEdges,
        Transparent,
        Wireframe
    }

    public enum ViewportStandardView
    {
        Isometric,
        Front,
        Back,
        Left,
        Right,
        Top,
        Bottom
    }

    public interface IViewportController
    {
        ViewportVisualStyle VisualStyle { get; }
        void SetVisualStyle(ViewportVisualStyle style);
        void SetStandardView(ViewportStandardView view);
        void FitAll();
        void Refresh();
        void ClearScene();
    }
}
