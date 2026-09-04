using ModelScript.Application.Services;
using ModelScript.Localization;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ModelScript.Scripting.Serialization
{
    /// <summary>
    /// ModelScript JSON schema v8.
    /// A command's stable Id is separated from its display Name; command references are kept centrally in "references";
    /// geometry/parameter values are kept in "values"; transforms are saved as a local, ordered child collection of the command
    /// and no longer reference target objects. Parameter group/description metadata is additive and optional for existing v8 files.
    /// </summary>
    public static class ScriptJsonSerializer
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);
        public const int CurrentSchemaVersion = 8;
        private static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

        private static readonly HashSet<string> RootFields = new(StringComparer.Ordinal)
        { "schemaVersion", "id", "name", "group", "originName", "parameters", "expressions", "commands", "placementPoints" };
        private static readonly HashSet<string> ParameterFields = new(StringComparer.Ordinal) { "name", "type", "defaultValue", "group", "description" };
        private static readonly HashSet<string> ExpressionFields = new(StringComparer.Ordinal) { "name", "type", "expression" };
        private static readonly HashSet<string> CommandFields = new(StringComparer.Ordinal) { "id", "type", "name", "appearance", "values", "references", "transforms" };
        private static readonly HashSet<string> AppearanceFields = new(StringComparer.Ordinal) { "color", "visible" };
        private static readonly HashSet<string> TransformFields = new(StringComparer.Ordinal) { "type", "name", "values" };
        private static readonly HashSet<string> PlacementFields = new(StringComparer.Ordinal) { "name", "point" };
        private static readonly HashSet<string> Point3Fields = new(StringComparer.Ordinal) { "x", "y", "z" };
        private static readonly HashSet<string> Point2Fields = new(StringComparer.Ordinal) { "x", "y" };

        public static string Serialize(ScriptInfo script)
        {
            ArgumentNullException.ThrowIfNull(script);
            ScriptModelContextService.Normalize(script);
            JsonObject root = new()
            {
                ["schemaVersion"] = CurrentSchemaVersion,
                ["id"] = script.Id,
                ["name"] = script.Name,
                ["group"] = script.Group,
                ["originName"] = EmptyToNull(script.OriginName),
                ["parameters"] = WriteParameters(script.ScriptParameterInfos),
                ["expressions"] = WriteExpressions(script.ScriptExpressions),
                ["commands"] = WriteCommands(script.InputCommands),
                ["placementPoints"] = WritePlacementPoints(script.PlacementPoints)
            };
            return root.ToJsonString(SerializerOptions);
        }

        public static ScriptInfo Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new InvalidDataException(T("Serializer_JsonEmpty"));
            JsonObject root = JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException(T("Serializer_RootObjectRequired"));
            ValidateFields(root, RootFields, "root");
            int version = RequiredInt(root, "schemaVersion");
            if (version != CurrentSchemaVersion)
                throw new InvalidDataException(T("Serializer_SchemaUnsupported", version, CurrentSchemaVersion));

            ScriptInfo script = new()
            {
                Id = RequiredString(root, "id"),
                Name = RequiredString(root, "name"),
                Group = RequiredString(root, "group"),
                OriginName = OptionalString(root, "originName"),
                ScriptParameterInfos = ReadParameters(RequiredArray(root, "parameters")),
                ScriptExpressions = ReadExpressions(RequiredArray(root, "expressions")),
                InputCommands = ReadCommands(RequiredArray(root, "commands")),
                PlacementPoints = ReadPlacementPoints(RequiredArray(root, "placementPoints"))
            };
            ScriptModelContextService.Normalize(script);
            return script;
        }

        public static ScriptInfo CloneScript(ScriptInfo source) => source == null ? null : Deserialize(Serialize(source));
        public static ScriptParameterInfo CloneParameter(ScriptParameterInfo source) => source == null ? null : ReadParameter(WriteParameter(source));
        public static ScriptExpressionInfo CloneExpression(ScriptExpressionInfo source) => source == null ? null : new ScriptExpressionInfo { Name = source.Name, ExpressionType = source.ExpressionType, Expression = source.Expression };
        public static BaseCommand CloneCommand(BaseCommand source) => source == null ? null : ReadCommand(WriteCommand(source));
        public static BaseTransformCommand CloneTransform(BaseTransformCommand source) => source == null ? null : ReadTransform(WriteTransform(source));

        private static JsonArray WriteParameters(IEnumerable<ScriptParameterInfo> values)
        {
            JsonArray array = new();
            foreach (ScriptParameterInfo p in values ?? Enumerable.Empty<ScriptParameterInfo>()) if (p != null) array.Add(WriteParameter(p));
            return array;
        }

        private static JsonObject WriteParameter(ScriptParameterInfo p) => new()
        {
            ["name"] = p.Name,
            ["type"] = p.ParameterType.ToString().ToLowerInvariant(),
            ["defaultValue"] = p.DefaultValue ?? string.Empty,
            ["group"] = EmptyToNull(p.Group),
            ["description"] = EmptyToNull(p.Description)
        };

        private static List<ScriptParameterInfo> ReadParameters(JsonArray array)
        {
            List<ScriptParameterInfo> result = new();
            foreach (JsonNode item in array)
                result.Add(ReadParameter(item as JsonObject ?? throw new InvalidDataException(T("Serializer_ArrayItemObjectRequired", "parameters"))));
            return result;
        }

        private static ScriptParameterInfo ReadParameter(JsonObject node)
        {
            ValidateFields(node, ParameterFields, "parameter");
            string type = RequiredString(node, "type");
            if (!Enum.TryParse(type, true, out ParameterTypeEnum parameterType) || !Enum.IsDefined(parameterType))
                throw new InvalidDataException(T("Serializer_UnknownParameterType", type));
            return new ScriptParameterInfo
            {
                Name = RequiredString(node, "name"),
                ParameterType = parameterType,
                DefaultValue = RequiredText(node, "defaultValue"),
                Group = OptionalString(node, "group"),
                Description = OptionalString(node, "description")
            };
        }

        private static JsonArray WriteExpressions(IEnumerable<ScriptExpressionInfo> values)
        {
            JsonArray array = new();
            foreach (ScriptExpressionInfo e in values ?? Enumerable.Empty<ScriptExpressionInfo>())
                if (e != null) array.Add(new JsonObject { ["name"] = e.Name, ["type"] = e.ExpressionType.ToString().ToLowerInvariant(), ["expression"] = e.Expression ?? string.Empty });
            return array;
        }

        private static List<ScriptExpressionInfo> ReadExpressions(JsonArray array)
        {
            List<ScriptExpressionInfo> result = new();
            foreach (JsonNode item in array)
            {
                JsonObject node = item as JsonObject ?? throw new InvalidDataException(T("Serializer_ArrayItemObjectRequired", "expressions"));
                ValidateFields(node, ExpressionFields, "expression");
                string type = RequiredString(node, "type");
                if (!Enum.TryParse(type, true, out ParameterTypeEnum expressionType) || !Enum.IsDefined(expressionType))
                    throw new InvalidDataException(T("Serializer_UnknownExpressionType", type));
                result.Add(new ScriptExpressionInfo { Name = RequiredString(node, "name"), ExpressionType = expressionType, Expression = RequiredText(node, "expression") });
            }
            return result;
        }

        private static JsonArray WriteCommands(IEnumerable<BaseCommand> values)
        {
            JsonArray array = new();
            foreach (BaseCommand command in values ?? Enumerable.Empty<BaseCommand>()) if (command != null) array.Add(WriteCommand(command));
            return array;
        }

        private static JsonObject WriteCommand(BaseCommand command)
        {
            ScriptObjectContract contract = ScriptSerializationContract.GetCommand(command.GetType());
            JsonObject values = WriteObjectProperties(command, contract.Values);
            JsonObject references = WriteObjectProperties(command, contract.References);
            JsonObject node = new()
            {
                ["id"] = command.Id,
                ["type"] = ScriptCommandFactory.GetCommandTypeId(command.GetType()),
                ["name"] = command.Name,
                ["appearance"] = new JsonObject { ["color"] = command.Color ?? string.Empty, ["visible"] = EmptyToNull(command.IsDraw) }
            };
            if (values.Count > 0) node["values"] = values;
            if (references.Count > 0) node["references"] = references;
            if (command.Transforms != null && command.Transforms.Count > 0) node["transforms"] = WriteTransforms(command.Transforms);
            return node;
        }

        private static List<BaseCommand> ReadCommands(JsonArray array)
        {
            List<BaseCommand> result = new();
            foreach (JsonNode item in array)
                result.Add(ReadCommand(item as JsonObject ?? throw new InvalidDataException(T("Serializer_ArrayItemObjectRequired", "commands"))));
            return result;
        }

        private static BaseCommand ReadCommand(JsonObject node)
        {
            ValidateFields(node, CommandFields, "command");
            BaseCommand command = ScriptCommandFactory.CreateCommand(RequiredString(node, "type")) ?? throw new InvalidDataException(T("Serializer_UnknownCommandType"));
            command.Id = RequiredString(node, "id");
            command.Name = RequiredString(node, "name");
            JsonObject appearance = RequiredObject(node, "appearance");
            ValidateFields(appearance, AppearanceFields, "appearance");
            command.Color = RequiredText(appearance, "color");
            command.IsDraw = OptionalString(appearance, "visible");
            ScriptObjectContract contract = ScriptSerializationContract.GetCommand(command.GetType());
            ReadObjectProperties(command, OptionalObject(node, "values"), contract.Values, "value");
            ReadObjectProperties(command, OptionalObject(node, "references"), contract.References, "reference");
            command.Transforms = node.TryGetPropertyValue("transforms", out JsonNode transformNode) && transformNode != null
                ? ReadTransforms(transformNode as JsonArray ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", "transforms", "array")))
                : new List<BaseTransformCommand>();
            return command;
        }

        private static JsonArray WriteTransforms(IEnumerable<BaseTransformCommand> values)
        {
            JsonArray array = new();
            foreach (BaseTransformCommand transform in values ?? Enumerable.Empty<BaseTransformCommand>()) if (transform != null) array.Add(WriteTransform(transform));
            return array;
        }

        private static JsonObject WriteTransform(BaseTransformCommand transform)
        {
            ScriptObjectContract contract = ScriptSerializationContract.GetTransform(transform.GetType());
            JsonObject values = WriteObjectProperties(transform, contract.Values);
            JsonObject node = new()
            {
                ["type"] = ScriptCommandFactory.GetTransformTypeId(transform.GetType()),
                ["name"] = transform.Name ?? string.Empty
            };
            if (values.Count > 0) node["values"] = values;
            return node;
        }

        private static List<BaseTransformCommand> ReadTransforms(JsonArray array)
        {
            List<BaseTransformCommand> result = new();
            foreach (JsonNode item in array)
                result.Add(ReadTransform(item as JsonObject ?? throw new InvalidDataException(T("Serializer_ArrayItemObjectRequired", "transforms"))));
            return result;
        }

        private static BaseTransformCommand ReadTransform(JsonObject node)
        {
            ValidateFields(node, TransformFields, "transform");
            BaseTransformCommand transform = ScriptCommandFactory.CreateTransform(RequiredString(node, "type"))
                ?? throw new InvalidDataException(T("Serializer_UnknownTransformType"));
            transform.Name = RequiredText(node, "name");
            ScriptObjectContract contract = ScriptSerializationContract.GetTransform(transform.GetType());
            ReadObjectProperties(transform, OptionalObject(node, "values"), contract.Values, "value");
            return transform;
        }

        private static JsonArray WritePlacementPoints(IEnumerable<ScriptPlacementPoint> points)
        {
            JsonArray array = new();
            foreach (ScriptPlacementPoint p in points ?? Enumerable.Empty<ScriptPlacementPoint>())
                if (p != null) array.Add(new JsonObject { ["name"] = p.Name ?? string.Empty, ["point"] = WritePoint3(p.Point) });
            return array;
        }

        private static List<ScriptPlacementPoint> ReadPlacementPoints(JsonArray array)
        {
            List<ScriptPlacementPoint> result = new();
            foreach (JsonNode item in array)
            {
                JsonObject node = item as JsonObject ?? throw new InvalidDataException(T("Serializer_ArrayItemObjectRequired", "placementPoints"));
                ValidateFields(node, PlacementFields, "placementPoint");
                result.Add(new ScriptPlacementPoint { Name = RequiredText(node, "name"), Point = ReadPoint3(RequiredObject(node, "point")) });
            }
            return result;
        }

        private static JsonObject WriteObjectProperties(object instance, IReadOnlyList<ScriptPropertyContract> properties)
        {
            JsonObject result = new();
            foreach (ScriptPropertyContract property in properties ?? Array.Empty<ScriptPropertyContract>())
            {
                object value = property.Property.GetValue(instance);
                if (value == null) continue;
                JsonNode node = WriteValue(value, property.Property.PropertyType);
                if (node != null) result[property.JsonName] = node;
            }
            return result;
        }

        private static void ReadObjectProperties(
            object instance,
            JsonObject values,
            IReadOnlyList<ScriptPropertyContract> properties,
            string fieldKind)
        {
            if (values == null) return;

            Dictionary<string, ScriptPropertyContract> byName = (properties ?? Array.Empty<ScriptPropertyContract>())
                .ToDictionary(x => x.JsonName, x => x, StringComparer.Ordinal);
            foreach ((string name, JsonNode node) in values)
            {
                if (!byName.TryGetValue(name, out ScriptPropertyContract property))
                    throw new InvalidDataException(T("Serializer_FieldMissingOnType", instance.GetType().Name, fieldKind, name));

                property.Property.SetValue(instance, ReadValue(node, property.Property.PropertyType));
            }
        }

        private static JsonNode WriteValue(object value, Type type)
        {
            if (value == null) return null;
            if (value is PointString point3) return WritePoint3(point3);
            if (value is Point2String point2) return WritePoint2(point2);
            if (value is IEnumerable<PointString> points3) { JsonArray array = new(); foreach (PointString p in points3) array.Add(WritePoint3(p)); return array; }
            if (value is IEnumerable<Point2String> points2) { JsonArray array = new(); foreach (Point2String p in points2) array.Add(WritePoint2(p)); return array; }
            return JsonSerializer.SerializeToNode(value, type, SerializerOptions);
        }

        private static object ReadValue(JsonNode node, Type type)
        {
            if (type == typeof(PointString)) return ReadPoint3(RequireObjectNode(node, type.Name));
            if (type == typeof(Point2String)) return ReadPoint2(RequireObjectNode(node, type.Name));
            if (type == typeof(List<PointString>)) return RequireArrayNode(node, type.Name).Select(x => ReadPoint3(RequireObjectNode(x, type.Name))).ToList();
            if (type == typeof(List<Point2String>)) return RequireArrayNode(node, type.Name).Select(x => ReadPoint2(RequireObjectNode(x, type.Name))).ToList();
            return node == null ? null : node.Deserialize(type, SerializerOptions);
        }

        private static JsonObject WritePoint3(PointString p)
        {
            p ??= new PointString();
            return new JsonObject { ["x"] = p.X ?? string.Empty, ["y"] = p.Y ?? string.Empty, ["z"] = p.Z ?? string.Empty };
        }
        private static PointString ReadPoint3(JsonObject node)
        {
            ValidateFields(node, Point3Fields, "point3");
            return new PointString { X = RequiredText(node, "x"), Y = RequiredText(node, "y"), Z = RequiredText(node, "z") };
        }
        private static JsonObject WritePoint2(Point2String p)
        {
            p ??= new Point2String();
            return new JsonObject { ["x"] = p.X ?? string.Empty, ["y"] = p.Y ?? string.Empty };
        }
        private static Point2String ReadPoint2(JsonObject node)
        {
            ValidateFields(node, Point2Fields, "point2");
            return new Point2String { X = RequiredText(node, "x"), Y = RequiredText(node, "y") };
        }

        private static JsonArray RequiredArray(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                throw new InvalidDataException(T("Serializer_RequiredFieldMissing", name));
            return value as JsonArray ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "array"));
        }

        private static JsonObject RequiredObject(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                throw new InvalidDataException(T("Serializer_RequiredFieldMissing", name));
            return value as JsonObject ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "object"));
        }

        private static JsonObject OptionalObject(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                return null;
            return value as JsonObject ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "object"));
        }

        private static JsonArray RequireArrayNode(JsonNode node, string context) =>
            node as JsonArray ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", context, "array"));

        private static JsonObject RequireObjectNode(JsonNode node, string context) =>
            node as JsonObject ?? throw new InvalidDataException(T("Serializer_FieldTypeInvalid", context, "object"));

        private static void ValidateFields(JsonObject node, HashSet<string> allowed, string context)
        {
            if (node == null) return;
            foreach ((string name, _) in node) if (!allowed.Contains(name)) throw new InvalidDataException(T("Serializer_UndefinedField", context, name));
        }
        private static string RequiredString(JsonObject node, string name)
        {
            string value = RequiredText(node, name);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidDataException(T("Serializer_RequiredFieldMissing", name));
            return value;
        }

        private static string RequiredText(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                throw new InvalidDataException(T("Serializer_RequiredFieldMissing", name));
            try { return value.GetValue<string>(); }
            catch (Exception) { throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "string")); }
        }


        private static string OptionalString(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                return null;
            try { return value.GetValue<string>(); }
            catch (Exception) { throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "string")); }
        }

        private static int RequiredInt(JsonObject node, string name)
        {
            if (node == null || !node.TryGetPropertyValue(name, out JsonNode value) || value == null)
                throw new InvalidDataException(T("Serializer_RequiredFieldMissing", name));
            try { return value.GetValue<int>(); }
            catch (Exception) { throw new InvalidDataException(T("Serializer_FieldTypeInvalid", name, "integer")); }
        }
        private static string EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
        private static JsonSerializerOptions CreateOptions()
        {
            JsonSerializerOptions options = new()
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
            return options;
        }
    }
}
