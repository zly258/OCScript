using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Serialization;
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
    /// Provides command reference candidates and compatibility rules in one place.
    /// The model stores stable command Ids; presentation only formats names and short Ids.
    /// </summary>
    public static class ScriptCommandReferenceService
    {
        public static IReadOnlyList<CommandReferenceOption> GetOptions(object owner, string propertyName)
        {
            IEnumerable<BaseCommand> commands = owner is BaseCommand command
                ? command.InputCommands ?? Enumerable.Empty<BaseCommand>()
                : Enumerable.Empty<BaseCommand>();

            BaseCommand current = owner as BaseCommand;
            return commands
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id))
                .Where(x => current == null || !string.Equals(x.Id, current.Id, StringComparison.OrdinalIgnoreCase))
                .Where(x => IsCompatible(owner, propertyName, x))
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

        public static bool IsCompatible(object owner, string propertyName, BaseCommand candidate)
        {
            if (owner == null || candidate == null)
                return false;

            propertyName ??= string.Empty;
            return owner switch
            {
                BooleanSolidCommand boolean when propertyName == nameof(BooleanSolidCommand.TargetId) =>
                    candidate is SolidCommand && !(boolean.ToolIds ?? Enumerable.Empty<string>()).Contains(candidate.Id, StringComparer.OrdinalIgnoreCase),
                BooleanSolidCommand boolean when propertyName == nameof(BooleanSolidCommand.ToolIds) =>
                    candidate is SolidCommand && !string.Equals(boolean.TargetId, candidate.Id, StringComparison.OrdinalIgnoreCase),
                BooleanSolidCommand => candidate is SolidCommand,
                OffsetSolidCommand when propertyName == nameof(OffsetSolidCommand.TargetId) => candidate is SolidCommand,
                LoftSolidCommand => candidate is ShapeCommand || candidate is LineCommand,
                SweepSolidCommand when propertyName == nameof(SweepSolidCommand.PathId) => candidate is ICurveCommand,
                SweepSolidCommand when propertyName == nameof(SweepSolidCommand.ProfileId) => candidate is ShapeCommand || candidate is LineCommand,
                ExtrudeSolidCommand => candidate is ShapeCommand || candidate is LineCommand,
                RevolutionSolidCommand => candidate is ShapeCommand || candidate is LineCommand,
                ComboShapeCommand => candidate is LineCommand,
                GroupCommand => true,
                _ => true
            };
        }

        public static IReadOnlyList<string> GetReferencedCommandIds(BaseCommand command) =>
            ScriptSerializationContract.GetCommandReferenceIds(command).ToList();

        public static BaseCommand FindReferencedCommand(object owner, string id)
        {
            if (owner is not BaseCommand command || string.IsNullOrWhiteSpace(id))
                return null;

            return (command.InputCommands ?? Enumerable.Empty<BaseCommand>())
                .FirstOrDefault(x => x != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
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
