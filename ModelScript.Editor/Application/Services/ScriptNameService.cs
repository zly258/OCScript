using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Transforms;
using ModelScript.Scripting;
using ModelScript.Scripting.Factories;
using ModelScript.Localization;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Application.Services
{
    /// <summary>
    /// Name generation service.
    /// Generates conflict-free names for scripts, parameters, commands, and transforms.
    /// </summary>
    public sealed class ScriptNameService
    {
        private readonly LanguageManager _languageManager = LanguageManager.Instance;

        private string T(string key) => _languageManager.GetString(key);

        public string GenerateScriptName(IEnumerable<string> existingNames)
        {
            return GenerateUniqueName(T("Menu_NewScript"), existingNames);
        }

        public string GenerateParameterName(IEnumerable<ScriptParameterInfo> parameters, IEnumerable<string> reservedNames = null)
        {
            IEnumerable<string> parameterNames = (parameters ?? Array.Empty<ScriptParameterInfo>())
                .Select(p => p == null ? null : p.Name);
            HashSet<string> existingNames = new HashSet<string>(
                parameterNames.Concat(reservedNames ?? Array.Empty<string>())
                    .Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase);

            for (int index = 0; index < 1000; index++)
            {
                string candidate = ToAlphabeticName(index);
                if (!existingNames.Contains(candidate))
                    return candidate;
            }

            return GenerateUniqueName("A", existingNames);
        }

        public string GenerateCommandName(ScriptInfo script, BaseCommand command)
        {
            string baseName = GetCommandTypeDisplayName(command);

            IEnumerable<string> names = script == null || script.InputCommands == null
                ? Array.Empty<string>()
                : script.InputCommands.Select(x => x.Name);

            return GenerateUniqueName(baseName, names);
        }

        public string GenerateTransformName(ScriptInfo script, BaseTransformCommand transform)
        {
            string baseName = GetTransformDisplayName(transform);

            IEnumerable<string> names = script?.InputCommands == null
                ? Array.Empty<string>()
                : script.InputCommands.Where(x => x != null)
                    .SelectMany(x => x.Transforms ?? new List<BaseTransformCommand>())
                    .Select(x => x?.Name);

            return GenerateUniqueName(baseName, names);
        }

        public string GetTransformDisplayName(BaseTransformCommand transform)
        {
            if (transform == null)
                return T("Category_Transform");

            CommandDescriptor descriptor = ScriptCommandFactory.GetTransformDescriptor(transform.GetType());
            if (descriptor != null && !string.IsNullOrWhiteSpace(descriptor.DisplayNameKey))
            {
                string localized = _languageManager.GetString(descriptor.DisplayNameKey);
                if (!string.IsNullOrWhiteSpace(localized))
                    return localized;
            }

            return transform.GetType().Name;
        }

        public string GetParameterDisplayName(ScriptParameterInfo parameter)
        {
            if (parameter == null)
                return string.Empty;

            return string.IsNullOrWhiteSpace(parameter.Name) ? GenerateParameterName(null) : parameter.Name;
        }

        public string GetCommandDisplayName(BaseCommand command)
        {
            if (command == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(command.Name) && !string.Equals(command.Name, command.GetType().Name, StringComparison.Ordinal))
                return command.Name;

            return GetCommandTypeDisplayName(command);
        }

        private string GetCommandTypeDisplayName(BaseCommand command)
        {
            if (command == null)
                return string.Empty;

            CommandDescriptor descriptor = ScriptCommandFactory.GetCommandDescriptor(command.GetType());
            if (descriptor != null && !string.IsNullOrWhiteSpace(descriptor.DisplayNameKey))
            {
                string localized = _languageManager.GetString(descriptor.DisplayNameKey);
                if (!string.IsNullOrWhiteSpace(localized) &&
                    !string.Equals(localized, descriptor.DisplayNameKey, StringComparison.Ordinal))
                {
                    return localized;
                }
            }

            return command.GetType().Name;
        }

        public string GetTransformTreeDisplayName(BaseTransformCommand transform)
        {
            if (transform == null)
                return string.Empty;

            if (!string.IsNullOrWhiteSpace(transform.Name) &&
                !string.Equals(transform.Name, transform.GetType().Name, StringComparison.Ordinal))
            {
                return transform.Name;
            }

            return GetTransformDisplayName(transform);
        }

        public string GenerateUniqueName(string baseName, IEnumerable<string> existingNames)
        {
            if (string.IsNullOrWhiteSpace(baseName))
                baseName = T("DisplayName_Name");

            HashSet<string> nameSet = new HashSet<string>(
                (existingNames ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase);
            string name = baseName;
            int index = 1;
            while (nameSet.Contains(name))
            {
                index++;
                name = baseName + index;
            }

            return name;
        }

        private static string ToAlphabeticName(int index)
        {
            if (index < 0)
                return "A";

            string name = string.Empty;
            int value = index;
            do
            {
                name = (char)('A' + (value % 26)) + name;
                value = (value / 26) - 1;
            }
            while (value >= 0);

            return name;
        }
    }
}
