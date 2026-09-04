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
    public sealed class ScriptModelContextTests
    {
        [TestMethod]
        public void NormalizeAttachesExplicitNestedValueScopes()
        {
            ScriptInfo script = new()
            {
                Id = "0123456789abcdef0123456789abcdef",
                Name = "Context"
            };
            ScriptParameterInfo parameter = new()
            {
                Name = "D",
                ParameterType = ParameterTypeEnum.Double,
                DefaultValue = "100"
            };
            ScriptExpressionInfo expression = new()
            {
                Name = "R",
                ExpressionType = ParameterTypeEnum.Double,
                Expression = "D / 2"
            };
            script.ScriptParameterInfos.Add(parameter);
            script.ScriptExpressions.Add(expression);

            LineStringCommand line = new()
            {
                Id = "11111111111111111111111111111111",
                Name = "Line",
                Points = new List<Point2String>
                {
                    new() { X = "0", Y = "R" },
                    new() { X = "D", Y = "0" }
                }
            };

            MirrorCommand mirror = new()
            {
                Name = "Mirror",
                PointStr1 = new PointString { X = "0", Y = "0", Z = "0" },
                PointStr2 = new PointString { X = "D", Y = "0", Z = "0" }
            };
            DiscreteArrayCommand discrete = new()
            {
                Name = "Offsets",
                Offsets = new List<PointString>
                {
                    new() { X = "D", Y = "0", Z = "0" }
                }
            };
            BoxSolidCommand box = new()
            {
                Id = "22222222222222222222222222222222",
                Name = "Box",
                OriginX = "0",
                OriginY = "0",
                OriginZ = "0",
                Length = "D",
                Width = "D",
                Height = "D"
            };
            box.Transforms.Add(mirror);
            box.Transforms.Add(discrete);
            script.InputCommands.Add(line);
            script.InputCommands.Add(box);

            ScriptModelContextService.Normalize(script);

            Assert.AreSame(script.ScriptParameterInfos, parameter.RuntimeScriptParameterInfos);
            Assert.AreSame(script.ScriptExpressions, expression.RuntimeScriptExpressionInfos);
            Assert.AreSame(script.ScriptParameterInfos, line.Points[0].RuntimeScriptParameterInfos);
            Assert.AreSame(script.ScriptExpressions, line.Points[1].RuntimeScriptExpressionInfos);
            Assert.AreSame(script.ScriptParameterInfos, mirror.PointStr1.RuntimeScriptParameterInfos);
            Assert.AreSame(script.ScriptExpressions, mirror.PointStr2.RuntimeScriptExpressionInfos);
            Assert.AreSame(script.ScriptParameterInfos, discrete.Offsets[0].RuntimeScriptParameterInfos);
            Assert.AreSame(script.ScriptExpressions, discrete.Offsets[0].RuntimeScriptExpressionInfos);
        }
    }
}
