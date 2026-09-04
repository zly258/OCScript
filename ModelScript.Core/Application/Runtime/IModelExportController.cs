namespace ModelScript.Application.Runtime
{
    /// <summary>Export capability for the currently generated model. The file extension selects the CAD format.</summary>
    public interface IModelExportController
    {
        bool HasModel { get; }
        void ExportModel(string filePath);
    }
}
