using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ModelScript.Presentation.PropertyGrid
{
    /// <summary>
    /// PropertyGrid adapter used by preview mode. It exposes only script input parameters and keeps
    /// edited values in a transient preview session until the user explicitly saves them.
    /// </summary>
    internal sealed class ScriptParameterPreviewModel : ICustomTypeDescriptor
    {
        private readonly ScriptInfo _script;
        private readonly Dictionary<ScriptParameterInfo, string> _previewValues;

        public ScriptParameterPreviewModel(ScriptInfo script)
        {
            _script = script ?? throw new ArgumentNullException(nameof(script));
            _previewValues = (_script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
                .Where(parameter => parameter != null)
                .ToDictionary(parameter => parameter, parameter => parameter.DefaultValue ?? string.Empty);
        }

        public bool IsForScript(ScriptInfo script) => ReferenceEquals(_script, script);

        public bool HasChanges => (_script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
            .Where(parameter => parameter != null)
            .Any(parameter => !string.Equals(parameter.DefaultValue ?? string.Empty, GetPreviewText(parameter), StringComparison.Ordinal));

        public Dictionary<ScriptParameterInfo, string> CaptureScriptDefaults() =>
            (_script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
                .Where(parameter => parameter != null)
                .ToDictionary(parameter => parameter, parameter => parameter.DefaultValue ?? string.Empty);

        public bool ApplyToScript()
        {
            bool changed = false;
            foreach (ScriptParameterInfo parameter in _script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
            {
                if (parameter == null)
                    continue;

                string previewValue = GetPreviewText(parameter);
                if (string.Equals(parameter.DefaultValue ?? string.Empty, previewValue, StringComparison.Ordinal))
                    continue;

                parameter.DefaultValue = previewValue;
                changed = true;
            }
            return changed;
        }

        public static void RestoreScriptDefaults(IReadOnlyDictionary<ScriptParameterInfo, string> values)
        {
            if (values == null)
                return;

            foreach (KeyValuePair<ScriptParameterInfo, string> pair in values)
            {
                if (pair.Key != null)
                    pair.Key.DefaultValue = pair.Value ?? string.Empty;
            }
        }

        public Dictionary<string, object> BuildRuntimeValues()
        {
            List<ScriptParameterInfo> parameters = (_script.ScriptParameterInfos ?? new List<ScriptParameterInfo>())
                .Where(parameter => parameter != null)
                .Select(parameter => new ScriptParameterInfo
                {
                    Name = parameter.Name,
                    ParameterType = parameter.ParameterType,
                    DefaultValue = GetPreviewText(parameter),
                    Group = parameter.Group,
                    Description = parameter.Description,
                    ScriptId = parameter.ScriptId
                })
                .ToList();

            return ParameterHelper.GetScriptValues(parameters, _script.ScriptExpressions);
        }

        public AttributeCollection GetAttributes() => AttributeCollection.Empty;
        public string GetClassName() => nameof(ScriptParameterPreviewModel);
        public string GetComponentName() => _script.Name ?? string.Empty;
        public TypeConverter GetConverter() => new TypeConverter();
        public EventDescriptor GetDefaultEvent() => null;
        public PropertyDescriptor GetDefaultProperty() => null;
        public object GetEditor(Type editorBaseType) => null;
        public EventDescriptorCollection GetEvents(Attribute[] attributes) => EventDescriptorCollection.Empty;
        public EventDescriptorCollection GetEvents() => EventDescriptorCollection.Empty;

        public PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            IEnumerable<ScriptParameterInfo> parameters = _script.ScriptParameterInfos ?? Enumerable.Empty<ScriptParameterInfo>();
            PropertyDescriptor[] descriptors = parameters
                .Where(parameter => parameter != null && !string.IsNullOrWhiteSpace(parameter.Name))
                .Select((parameter, index) => (PropertyDescriptor)new ParameterDescriptor(this, parameter, index))
                .ToArray();
            return new PropertyDescriptorCollection(descriptors, true);
        }

        public PropertyDescriptorCollection GetProperties() => GetProperties(null);
        public object GetPropertyOwner(PropertyDescriptor pd) => this;

        private string GetPreviewText(ScriptParameterInfo parameter)
        {
            return parameter != null && _previewValues.TryGetValue(parameter, out string value)
                ? value ?? string.Empty
                : parameter?.DefaultValue ?? string.Empty;
        }

        private void SetPreviewText(ScriptParameterInfo parameter, string value)
        {
            if (parameter != null)
                _previewValues[parameter] = value ?? string.Empty;
        }

        private sealed class ParameterDescriptor : PropertyDescriptor
        {
            private readonly ScriptParameterPreviewModel _owner;
            private readonly ScriptParameterInfo _parameter;

            public ParameterDescriptor(ScriptParameterPreviewModel owner, ScriptParameterInfo parameter, int index)
                : base($"Parameter_{index}_{parameter?.Name}", Array.Empty<Attribute>())
            {
                _owner = owner ?? throw new ArgumentNullException(nameof(owner));
                _parameter = parameter ?? throw new ArgumentNullException(nameof(parameter));
            }

            public override string DisplayName
            {
                get
                {
                    string name = _parameter.Name?.Trim() ?? string.Empty;
                    string description = _parameter.Description?.Trim() ?? string.Empty;
                    return string.IsNullOrWhiteSpace(description) ? name : $"{description} ({name})";
                }
            }

            public override string Category => string.IsNullOrWhiteSpace(_parameter.Group)
                ? LanguageManager.Instance.GetString("Parameter_DefaultGroup")
                : _parameter.Group.Trim();

            public override string Description => _parameter.Description?.Trim() ?? string.Empty;
            public override Type ComponentType => typeof(ScriptParameterPreviewModel);
            public override bool IsReadOnly => false;
            public override Type PropertyType => GetPropertyType(_parameter.ParameterType);

            public override bool CanResetValue(object component) => false;

            public override object GetValue(object component)
            {
                string text = _owner.GetPreviewText(_parameter);
                if (ParameterHelper.TryConvertParameterValue(text, _parameter.ParameterType, out object value))
                    return value;
                return GetFallbackValue(_parameter.ParameterType, text);
            }

            public override void ResetValue(object component)
            {
            }

            public override void SetValue(object component, object value)
            {
                string text = FormatValue(value, _parameter.ParameterType);
                if (!ParameterHelper.TryConvertParameterValue(text, _parameter.ParameterType, out object converted))
                {
                    throw new FormatException(LanguageManager.Instance.GetString(
                        "Validation_ParameterDefaultTypeMismatch",
                        _parameter.Name,
                        _parameter.ParameterType.ToString()));
                }

                _owner.SetPreviewText(_parameter, FormatConvertedValue(converted, _parameter.ParameterType));
                OnValueChanged(component, EventArgs.Empty);
            }

            public override bool ShouldSerializeValue(object component) => false;

            private static Type GetPropertyType(ParameterTypeEnum type) => type switch
            {
                ParameterTypeEnum.Integer => typeof(int),
                ParameterTypeEnum.Double => typeof(double),
                ParameterTypeEnum.Degree => typeof(double),
                ParameterTypeEnum.Boolean => typeof(bool),
                _ => typeof(string)
            };

            private static object GetFallbackValue(ParameterTypeEnum type, string text) => type switch
            {
                ParameterTypeEnum.Integer => 0,
                ParameterTypeEnum.Double => 0d,
                ParameterTypeEnum.Degree => 0d,
                ParameterTypeEnum.Boolean => false,
                _ => text ?? string.Empty
            };

            private static string FormatValue(object value, ParameterTypeEnum type)
            {
                if (value == null)
                    return string.Empty;

                return type switch
                {
                    ParameterTypeEnum.Integer => Convert.ToInt32(value, CultureInfo.CurrentCulture).ToString(CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Double => Convert.ToDouble(value, CultureInfo.CurrentCulture).ToString("G17", CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Degree => Convert.ToDouble(value, CultureInfo.CurrentCulture).ToString("G17", CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Boolean => Convert.ToBoolean(value, CultureInfo.CurrentCulture) ? "true" : "false",
                    _ => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty
                };
            }

            private static string FormatConvertedValue(object value, ParameterTypeEnum type) => type switch
            {
                ParameterTypeEnum.Integer => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                ParameterTypeEnum.Double => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("G17", CultureInfo.InvariantCulture),
                ParameterTypeEnum.Degree => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("G17", CultureInfo.InvariantCulture),
                ParameterTypeEnum.Boolean => Convert.ToBoolean(value, CultureInfo.InvariantCulture) ? "true" : "false",
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
        }
    }
}
