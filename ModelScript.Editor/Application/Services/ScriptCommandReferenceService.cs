using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Application.Services
{
    public sealed class CommandReferenceOption
    {
        public string Id { get; init; }
        public string Name { get; init; }
        public string TypeName { get; init; }
        public string DisplayText => $"{Name}  [{ShortId}]";
        public string ShortId => string.IsNullOrWhiteSpace(Id) ? string.Empty : Id.Substring(0, Math.Min(8, Id.Length));
        public override string ToString() => DisplayText;
    }

    /// <summary>
    /// Provides command reference candidates in a unified way. The model stores Ids internally; the UI always shows name and short Id.
    /// </summary>
    public static class ScriptCommandReferenceService
    {
        public static IReadOnlyList<CommandReferenceOption> GetOptions(object owner, string propertyName)
        {
            List<BaseCommand> commands = owner switch
            {
                BaseCommand command => command.InputCommands ?? new List<BaseCommand>(),
                _ => new List<BaseCommand>()
            };

            IEnumerable<BaseCommand> filtered = commands.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id));
            BaseCommand current = owner as BaseCommand;
            if (current != null)
                filtered = filtered.Where(x => !string.Equals(x.Id, current.Id, StringComparison.OrdinalIgnoreCase));

            propertyName ??= string.Empty;
            if (owner is BooleanSolidCommand)
            {
                filtered = filtered.Where(x => x is SolidCommand);
            }
            else if (owner is LoftSolidCommand)
            {
                filtered = filtered.Where(x => x is ShapeCommand || x is LineCommand);
            }
            else if (owner is SweepSolidCommand && propertyName == nameof(SweepSolidCommand.PathId))
            {
                filtered = filtered.Where(x => x is LineCommand);
            }
            else if (owner is SweepSolidCommand && propertyName == nameof(SweepSolidCommand.ProfileId))
            {
                filtered = filtered.Where(x => x is ShapeCommand || x is LineCommand);
            }
            else if (owner is ExtrudeSolidCommand || owner is RevolutionSolidCommand)
            {
                filtered = filtered.Where(x => x is ShapeCommand || x is LineCommand);
            }
            else if (owner is ComboShapeCommand)
            {
                filtered = filtered.Where(x => x is LineCommand);
            }
            else if (owner is GroupCommand)
            {
                // all commands except self
            }

            return filtered
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
                .Select(x => new CommandReferenceOption
                {
                    Id = x.Id,
                    Name = string.IsNullOrWhiteSpace(x.Name) ? x.GetType().Name : x.Name,
                    TypeName = x.GetType().Name.EndsWith("Command", StringComparison.Ordinal) ? x.GetType().Name[..^"Command".Length] : x.GetType().Name
                })
                .ToList();
        }

        public static string GetDisplayText(object owner, string propertyName, string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return string.Empty;
            CommandReferenceOption option = GetOptions(owner, propertyName)
                .FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            return option?.DisplayText ?? $"[{id.Substring(0, Math.Min(8, id.Length))}]";
        }
    }
}
