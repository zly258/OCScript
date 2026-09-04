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
            "spline-line",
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
            "rotate",
            "scale"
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
        public void PointIsNotALineCommand()
        {
            Assert.IsFalse(typeof(LineCommand).IsAssignableFrom(typeof(PointCommand)));
            Assert.IsFalse(typeof(ICurveCommand).IsAssignableFrom(typeof(PointCommand)));
            Assert.IsTrue(typeof(ICurveCommand).IsAssignableFrom(typeof(LineStringCommand)));
            Assert.IsTrue(typeof(ICurveCommand).IsAssignableFrom(typeof(SplineLineCommand)));
            Assert.IsTrue(typeof(ICurveCommand).IsAssignableFrom(typeof(HelixCurveCommand)));
        }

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

            CommandDescriptor move = ScriptCommandFactory.GetTransformDescriptor(typeof(MoveCommand));
            Assert.IsNotNull(move);
            Assert.AreEqual("move", move.TypeId);
            Assert.AreEqual(CommandCategory.Transform, move.Category);
            Assert.AreEqual("Description_Move", move.DisplayNameKey);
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
        }

        [TestMethod]
        public void OutputCommandIdsIncludeOffsetDependencyFromPersistenceContract()
        {
            BoxSolidCommand source = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Source",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "10",
                Width = "10",
                Height = "10"
            };
            OffsetSolidCommand offset = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Offset",
                TargetId = source.Id,
                Offset = "2",
                Tolerance = "0.001"
            };

            ScriptInfo script = CreateScript();
            script.InputCommands.Add(source);
            script.InputCommands.Add(offset);

            CollectionAssert.AreEqual(new[] { offset.Id }, script.OutputCommandIds.ToArray());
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
