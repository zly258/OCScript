using ModelScript.Expressions;
using ModelScript.Expressions.Evaluation;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Presentation.PropertyGrid.Editors;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Runtime;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ModelScript.Scripting.Commands
{
    /// <summary>
    /// Base type for parameterized modeling commands. Id is the persistent, stable reference key; Name is display-only.
    /// </summary>
    public abstract class BaseCommand : IScriptRuntimeValueScope
    {
        private string _id;

        protected BaseCommand()
        {
            InputCommands = new List<BaseCommand>();
            Transforms = new List<BaseTransformCommand>();
            Color = "#D9E2EC";
            IsDraw = string.Empty;
        }

        [LocalizedDisplayName("DisplayName_ID"), LocalizedCategory("Category_Basic")]
        [ReadOnly(true)]
        [PropertyGridOrder(10)]
        public string Id
        {
            get => string.IsNullOrWhiteSpace(_id) ? _id = Guid.NewGuid().ToString("N") : _id;
            set => _id = value;
        }

        [LocalizedDisplayName("DisplayName_Type"), LocalizedCategory("Category_Basic")]
        [ReadOnly(true)]
        [PropertyGridOrder(15)]
        public string Type
        {
            get
            {
                CommandDescriptor descriptor = ScriptCommandFactory.GetCommandDescriptor(GetType());
                if (descriptor == null) return GetType().Name;
                string display = LanguageManager.Instance.GetString(descriptor.DisplayNameKey);
                return string.Equals(display, descriptor.DisplayNameKey, StringComparison.Ordinal)
                    ? GetType().Name
                    : display;
            }
        }

        [LocalizedDisplayName("DisplayName_Name"), LocalizedCategory("Category_Basic")]
        [PropertyGridOrder(20)]
        public string Name { get; set; }

        [LocalizedDisplayName("DisplayName_Color"), LocalizedCategory("Category_Appearance")]
        [Editor(typeof(CommandColorPropertyEditor), typeof(System.Drawing.Design.UITypeEditor))]
        [PropertyGridOrder(30)]
        public string Color { get; set; }

        [LocalizedDisplayName("DisplayName_IsDraw"), LocalizedCategory("Category_Appearance")]
        [TypeConverter(typeof(ValueReferenceTypeConverter))]
        [PropertyGridOrder(40)]
        public string IsDraw { get; set; }


        [Browsable(false)]
        public virtual IEnumerable<string> ReferencedCommandIds => Array.Empty<string>();

        [Browsable(false)]
        public List<BaseTransformCommand> Transforms { get; set; }

        [Browsable(false)]
        public List<BaseCommand> InputCommands { get; set; }

        [Browsable(false)]
        public string ScriptId { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> RuntimeScriptParameterInfos { get; set; }

        [Browsable(false)]
        public List<ScriptExpressionInfo> RuntimeScriptExpressionInfos { get; set; }

        [Browsable(false)]
        public List<ScriptParameterInfo> ScriptParameterInfos => RuntimeScriptParameterInfos ?? new List<ScriptParameterInfo>();

        [Browsable(false)]
        public List<ScriptExpressionInfo> ScriptExpressionInfos => RuntimeScriptExpressionInfos ?? new List<ScriptExpressionInfo>();

        [Browsable(false)]
        public Dictionary<string, object> ScriptParameterValues => ParameterHelper.GetScriptValues(ScriptParameterInfos, ScriptExpressionInfos);

        [Browsable(false)]
        public Dictionary<string, BaseCommand> CommandById => BuildCommandDictionary<BaseCommand>();

        [Browsable(false)]
        public Dictionary<string, LineCommand> LineCommandById => BuildCommandDictionary<LineCommand>();

        [Browsable(false)]
        public Dictionary<string, ShapeCommand> ShapeCommandById => BuildCommandDictionary<ShapeCommand>();

        [Browsable(false)]
        public Dictionary<string, SolidCommand> SolidCommandById => BuildCommandDictionary<SolidCommand>();

        public bool GetIsDraw()
        {
            if (string.IsNullOrWhiteSpace(IsDraw))
                return true;

            Dictionary<string, object> values = ScriptParameterValues;
            ExpressionEvaluationResult evaluation = ExpressionEngine.Evaluate(IsDraw, values);
            if (!evaluation.Success)
                throw new InvalidOperationException(evaluation.ErrorMessage);

            if (BooleanValueParser.TryParse(evaluation.RawValue, out bool visible))
                return visible;

            throw new InvalidOperationException(LanguageManager.Instance.GetString("Converter_InvalidBoolean", IsDraw));
        }

        private Dictionary<string, TCommand> BuildCommandDictionary<TCommand>() where TCommand : BaseCommand
        {
            Dictionary<string, TCommand> result = new Dictionary<string, TCommand>(StringComparer.OrdinalIgnoreCase);
            foreach (BaseCommand command in InputCommands ?? new List<BaseCommand>())
            {
                if (command is not TCommand typed || string.IsNullOrWhiteSpace(typed.Id))
                    continue;

                result[typed.Id] = typed;
            }
            return result;
        }
    }
}
