namespace ModelScript.Scripting.Commands.Curves
{
    /// <summary>
    /// Marks commands whose output is a curve suitable for path-based operations.
    /// Point and profile commands intentionally do not implement this capability.
    /// </summary>
    public interface ICurveCommand
    {
    }
}
