using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Scripting;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using ModelScript.Scripting.Transforms;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptSerializationTests
    {
        private static readonly string[] ExpectedCommandTypeIds =
        {
            "arc-line",
            "boolean-solid",
            "box-solid",
            "circle-shape",
            "combo-shape",
            "cone-solid",
            "cylinder-solid",
            "ellipse-arc-line",
            "ellipse-shape",
            "ellipsoid-solid",
            "extrude-solid",
            "group",
            "helix-curve",
            "line-string",
            "loft-solid",
            "offset-solid",
            "point",
            "rectangle-shape",
            "regular-polygon-shape",
            "revolution-solid",
            "sphere-solid",
            "sweep-solid",
            "torus-solid",
            "tube-solid",
            "wedge-solid"
        };

        private static readonly string[] ExpectedTransformTypeIds =
        {
            "chamfer",
            "circle-array",
            "discrete-array",
            "fillet",
            "line-array",
            "mirror",
            "move",
            "rectangle-array",
            "rotate"
        };

        private static readonly string[] ExpectedBoxValueFields =
        {
            "height",
            "length",
            "originX",
            "originY",
            "originZ",
            "width"
        };

        [TestMethod]
        public void SupportedCommandTypeIdsAreStable()
        {
            string[] actual = SupportedCommandCatalog.CommandTypes
                .Select(ScriptCommandFactory.GetCommandTypeId)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(ExpectedCommandTypeIds, actual);
        }

        [TestMethod]
        public void SupportedTransformTypeIdsAreStable()
        {
            string[] actual = SupportedCommandCatalog.TransformTypes
                .Select(ScriptCommandFactory.GetTransformTypeId)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(ExpectedTransformTypeIds, actual);
        }

        [TestMethod]
        public void AllSupportedCommandsRoundTripPreservesTypeAndId()
        {
            int index = 1;
            foreach (Type type in SupportedCommandCatalog.CommandTypes)
            {
                BaseCommand command = ScriptCommandFactory.CreateCommand(type);
                Assert.IsNotNull(command, type.FullName);

                command.Id = index.ToString("x32", CultureInfo.InvariantCulture);
                command.Name = type.Name;

                ScriptInfo script = CreateScript();
                script.InputCommands.Add(command);

                ScriptInfo restored = ScriptJsonSerializer.Deserialize(ScriptJsonSerializer.Serialize(script));

                Assert.AreEqual(1, restored.InputCommands.Count, type.FullName);
                Assert.AreEqual(type, restored.InputCommands[0].GetType(), type.FullName);
                Assert.AreEqual(command.Id, restored.InputCommands[0].Id, type.FullName);
                index++;
            }
        }

        [TestMethod]
        public void AllSupportedTransformsRoundTripPreservesType()
        {
            int index = 1;
            foreach (Type type in SupportedCommandCatalog.TransformTypes)
            {
                BaseTransformCommand transform = ScriptCommandFactory.CreateTransform(type);
                Assert.IsNotNull(transform, type.FullName);
                transform.Name = type.Name;

                BaseCommand owner = ScriptCommandFactory.CreateCommand("box-solid");
                Assert.IsNotNull(owner);
                owner.Id = index.ToString("x32", CultureInfo.InvariantCulture);
                owner.Name = "Owner";
                owner.Transforms.Add(transform);

                ScriptInfo script = CreateScript();
                script.InputCommands.Add(owner);

                ScriptInfo restored = ScriptJsonSerializer.Deserialize(ScriptJsonSerializer.Serialize(script));

                Assert.AreEqual(1, restored.InputCommands.Count, type.FullName);
                Assert.AreEqual(1, restored.InputCommands[0].Transforms.Count, type.FullName);
                Assert.AreEqual(type, restored.InputCommands[0].Transforms[0].GetType(), type.FullName);
                index++;
            }
        }

        [TestMethod]
        public void CatalogDescriptorsUseExplicitStableMetadata()
        {
            CommandDescriptor point = ScriptCommandFactory.GetCommandDescriptor(typeof(PointCommand));
            Assert.IsNotNull(point);
            Assert.AreEqual("point", point.TypeId);
            Assert.AreEqual(CommandCategory.Curve, point.Category);
            Assert.AreEqual("Description_PointCommand", point.DisplayNameKey);
            Assert.IsTrue(string.IsNullOrEmpty(point.IconKey));

            CommandDescriptor move = ScriptCommandFactory.GetTransformDescriptor(typeof(MoveCommand));
            Assert.IsNotNull(move);
            Assert.AreEqual("move", move.TypeId);
            Assert.AreEqual(CommandCategory.Transform, move.Category);
            Assert.AreEqual("Description_Move", move.DisplayNameKey);
            Assert.AreEqual("Move", move.IconKey);
        }

        [TestMethod]
        public void OutputCommandIdsUseExplicitCommandDependencies()
        {
            PointCommand profile = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Profile"
            };
            ExtrudeSolidCommand extrude = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Extrude",
                ProfileId = profile.Id
            };

            ScriptInfo script = CreateScript();
            script.InputCommands.Add(profile);
            script.InputCommands.Add(extrude);

            Assert.AreEqual(1, script.OutputCommandIds.Count);
            Assert.AreEqual(extrude.Id, script.OutputCommandIds[0]);
            string[] references = extrude.ReferencedCommandIds.ToArray();
            Assert.AreEqual(1, references.Length);
            Assert.AreEqual(profile.Id, references[0]);
        }

        [TestMethod]
        public void ReferencedCommandIdsMatchPersistedReferenceValues()
        {
            PointCommand point = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Point"
            };
            BoxSolidCommand box = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Box",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "10",
                Width = "10",
                Height = "10"
            };
            BaseCommand[] commands =
            {
                new ExtrudeSolidCommand { Id = "30000000000000000000000000000001", Name = "Extrude", ProfileId = point.Id },
                new RevolutionSolidCommand { Id = "30000000000000000000000000000002", Name = "Revolve", ProfileId = point.Id },
                new SweepSolidCommand { Id = "30000000000000000000000000000003", Name = "Sweep", ProfileId = point.Id, PathId = box.Id },
                new LoftSolidCommand { Id = "30000000000000000000000000000004", Name = "Loft", SectionIds = new() { point.Id, box.Id } },
                new BooleanSolidCommand { Id = "30000000000000000000000000000005", Name = "Boolean", TargetId = box.Id, ToolIds = new() { point.Id } },
                new ModelScript.Scripting.Commands.Profiles.ComboShapeCommand { Id = "30000000000000000000000000000006", Name = "Combo", LineIds = new() { point.Id } },
                new ModelScript.Scripting.Commands.Groups.GroupCommand { Id = "30000000000000000000000000000007", Name = "Group", CommandIds = new() { point.Id, box.Id } }
            };

            foreach (BaseCommand command in commands)
            {
                ScriptInfo script = CreateScript();
                script.InputCommands.Add(command);

                JsonObject root = JsonNode.Parse(ScriptJsonSerializer.Serialize(script))!.AsObject();
                JsonObject references = root["commands"]!.AsArray()[0]!["references"]!.AsObject();

                string[] persisted = references
                    .SelectMany(x => x.Value is JsonArray array
                        ? array.Select(item => item?.GetValue<string>() ?? string.Empty)
                        : new[] { x.Value?.GetValue<string>() ?? string.Empty })
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                string[] runtime = command.ReferencedCommandIds
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                CollectionAssert.AreEqual(runtime, persisted, command.GetType().FullName);
            }
        }

        [TestMethod]
        public void SerializeBoxUsesStableExplicitValueFields()
        {
            BaseCommand command = ScriptCommandFactory.CreateCommand("box-solid");
            Assert.IsInstanceOfType<BoxSolidCommand>(command);
            BoxSolidCommand box = (BoxSolidCommand)command;
            box.Id = "0123456789abcdef0123456789abcdef";
            box.Name = "Box";
            box.OriginX = "1";
            box.OriginY = "2";
            box.OriginZ = "3";
            box.Length = "10";
            box.Width = "20";
            box.Height = "30";

            ScriptInfo script = CreateScript();
            script.InputCommands.Add(box);

            JsonObject root = JsonNode.Parse(ScriptJsonSerializer.Serialize(script))!.AsObject();
            JsonObject values = root["commands"]!.AsArray()[0]!["values"]!.AsObject();
            string[] actual = values.Select(x => x.Key).OrderBy(x => x, StringComparer.Ordinal).ToArray();

            CollectionAssert.AreEqual(ExpectedBoxValueFields, actual);
        }

        [TestMethod]
        public void DeserializeUnknownCommandValueFieldIsRejected()
        {
            BoxSolidCommand box = (BoxSolidCommand)ScriptCommandFactory.CreateCommand("box-solid");
            box.Id = "0123456789abcdef0123456789abcdef";
            box.Name = "Box";
            box.OriginX = "0";
            box.OriginY = "0";
            box.OriginZ = "0";
            box.Length = "10";
            box.Width = "20";
            box.Height = "30";

            ScriptInfo script = CreateScript();
            script.InputCommands.Add(box);

            JsonObject root = JsonNode.Parse(ScriptJsonSerializer.Serialize(script))!.AsObject();
            root["commands"]!.AsArray()[0]!["values"]!.AsObject()["unexpected"] = "x";

            Assert.ThrowsExactly<InvalidDataException>(() => ScriptJsonSerializer.Deserialize(root.ToJsonString()));
        }

        [TestMethod]
        public void DeserializeUnknownRootFieldIsRejected()
        {
            string json =
                "{\n" +
                "  \"schemaVersion\": 8,\n" +
                "  \"id\": \"fedcba9876543210fedcba9876543210\",\n" +
                "  \"name\": \"StrictSchema\",\n" +
                "  \"group\": \"Tests\",\n" +
                "  \"parameters\": [],\n" +
                "  \"expressions\": [],\n" +
                "  \"commands\": [],\n" +
                "  \"placementPoints\": [],\n" +
                "  \"unexpected\": true\n" +
                "}";

            Assert.ThrowsExactly<InvalidDataException>(() => ScriptJsonSerializer.Deserialize(json));
        }

        private static ScriptInfo CreateScript()
        {
            return new ScriptInfo
            {
                Id = "fedcba9876543210fedcba9876543210",
                Name = "UnitTest",
                Group = "Tests"
            };
        }
    }
}
