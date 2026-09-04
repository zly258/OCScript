using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Application.Services;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Common;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System.Collections.Generic;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ScriptParameterReferenceTests
    {
        [TestMethod]
        public void RenameParameterReferencesUsesExplicitSchemaValuesAndAppearanceExpression()
        {
            ScriptInfo script = new()
            {
                Id = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                Name = "Rename"
            };
            script.ScriptParameterInfos.Add(new ScriptParameterInfo
            {
                Name = "Width",
                ParameterType = ParameterTypeEnum.Double,
                DefaultValue = "100"
            });
            script.ScriptExpressions.Add(new ScriptExpressionInfo
            {
                Name = "Half",
                ExpressionType = ParameterTypeEnum.Double,
                Expression = "Width / 2"
            });

            LineStringCommand line = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Line",
                Points = new List<Point2String>
                {
                    new() { X = "Width", Y = "Width + 1" }
                }
            };

            BoxSolidCommand box = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Box",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "Width",
                Width = "Width * 2",
                Height = "10",
                IsDraw = "Width > 0"
            };
            MoveCommand move = new()
            {
                Name = "Move",
                VecX = "Width",
                VecY = "0",
                VecZ = "0"
            };
            DiscreteArrayCommand discrete = new()
            {
                Name = "Offsets",
                Offsets = new List<PointString>
                {
                    new() { X = "Width", Y = "0", Z = "0" }
                }
            };
            box.Transforms.Add(move);
            box.Transforms.Add(discrete);
            script.InputCommands.Add(line);
            script.InputCommands.Add(box);

            Assert.IsTrue(ScriptParameterReferenceService.CountReferences(script, "Width") >= 8);

            int renamed = ScriptParameterReferenceService.RenameParameterReferences(script, "Width", "Length");

            Assert.IsTrue(renamed >= 8);
            Assert.AreEqual(0, ScriptParameterReferenceService.CountReferences(script, "Width"));
            Assert.IsTrue(ScriptParameterReferenceService.CountReferences(script, "Length") >= 8);
            Assert.AreEqual("Length / 2", script.ScriptExpressions[0].Expression);
            Assert.AreEqual("Length", line.Points[0].X);
            Assert.AreEqual("Length + 1", line.Points[0].Y);
            Assert.AreEqual("Length", box.Length);
            Assert.AreEqual("Length * 2", box.Width);
            Assert.AreEqual("Length > 0", box.IsDraw);
            Assert.AreEqual("Length", move.VecX);
            Assert.AreEqual("Length", discrete.Offsets[0].X);
        }
    }
}
