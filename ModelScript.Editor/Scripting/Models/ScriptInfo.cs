using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Serialization;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace ModelScript.Scripting.Models
{
    /// <summary>
    /// ModelScript parametric model document. Command references use only the stable Id; transforms are saved as local child objects of the command.
    /// </summary>
    public class ScriptInfo
    {
        private readonly LanguageManager _languageManager = LanguageManager.Instance;
        private readonly StringComparer _commandIdComparer = StringComparer.OrdinalIgnoreCase;
        private string _location;
        private string _group;
        private string _id;

        public ScriptInfo()
        {
            ScriptParameterInfos = new List<ScriptParameterInfo>();
            ScriptExpressions = new List<ScriptExpressionInfo>();
            InputCommands = new List<BaseCommand>();
            PlacementPoints = new List<ScriptPlacementPoint>();
        }

        [Browsable(false)]
        public string Location
        {
            get => string.IsNullOrWhiteSpace(_location) ? ScriptStoragePaths.GetScriptLibraryPath() : _location;
            set => _location = value;
        }

        [LocalizedDisplayName("DisplayName_Group"), LocalizedCategory("Category_BasicInfo")]
        public string Group
        {
            get => string.IsNullOrWhiteSpace(_group) ? "Default" : _group;
            set => _group = value;
        }

        [LocalizedDisplayName("DisplayName_ID"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        public string Id
        {
            get => string.IsNullOrWhiteSpace(_id) ? _id = Guid.NewGuid().ToString("N") : _id;
            set => _id = value;
        }

        [LocalizedDisplayName("DisplayName_Name"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        public string Name { get; set; }

        [LocalizedDisplayName("DisplayName_Type"), LocalizedCategory("Category_BasicInfo")]
        [ReadOnly(true)]
        [PropertyGridOrder(15)]
        public string Type => _languageManager.GetString("ScriptType_Model");

        [Browsable(false)]
        public List<ScriptParameterInfo> ScriptParameterInfos { get; set; }

        [Browsable(false)]
        public List<ScriptExpressionInfo> ScriptExpressions { get; set; }

        [Browsable(false)]
        public Dictionary<string, object> ScriptParameterValues => ParameterHelper.GetScriptValues(ScriptParameterInfos, ScriptExpressions);

        [Browsable(false)]
        public List<BaseCommand> InputCommands { get; set; }

        [Browsable(false)]
        public List<string> OutputCommandIds => GetOutputCommandIds(InputCommands);

        [Browsable(false)]
        public List<ScriptPlacementPoint> PlacementPoints { get; set; }

        [Browsable(false)]
        public string OriginName { get; set; }

        public List<string> GetOutputCommandIds(IEnumerable<BaseCommand> inputCommands)
        {
            List<BaseCommand> commands = (inputCommands ?? Enumerable.Empty<BaseCommand>()).Where(x => x != null).ToList();
            HashSet<string> consumed = new HashSet<string>(_commandIdComparer);

            foreach (BaseCommand command in commands)
            {
                foreach (string referenceId in ScriptSerializationContract.GetCommandReferenceIds(command))
                    consumed.Add(referenceId.Trim());
            }

            return commands
                .Where(x => !string.IsNullOrWhiteSpace(x.Id) && !consumed.Contains(x.Id))
                .Select(x => x.Id)
                .ToList();
        }

        public override string ToString() => $"Id={Id}, Name={Name}";
    }
}
