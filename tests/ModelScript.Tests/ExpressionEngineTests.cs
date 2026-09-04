using Microsoft.VisualStudio.TestTools.UnitTesting;
using ModelScript.Expressions;
using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;

namespace ModelScript.Tests
{
    [TestClass]
    public sealed class ExpressionEngineTests
    {
        [TestMethod]
        public void EvaluateWithVariablesAndArithmeticReturnsExpectedValue()
        {
            Dictionary<string, object> variables = new()
            {
                ["D"] = 100d
            };

            ExpressionEvaluationResult result = ExpressionEngine.Evaluate("D / 2 + 5", variables);

            Assert.IsTrue(result.Success, result.ErrorMessage);
            Assert.IsTrue(result.TryGetDouble(out double value));
            Assert.AreEqual(55d, value, 1e-9);
        }

        [TestMethod]
        public void EvaluateInvalidExpressionReturnsDiagnostic()
        {
            ExpressionEvaluationResult result = ExpressionEngine.Evaluate("1 +");

            Assert.IsFalse(result.Success);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.ErrorMessage));
        }

        [TestMethod]
        public void GetVariablesReturnsDistinctNamesIgnoringCase()
        {
            HashSet<string> variables = ExpressionEngine.GetVariables("Width + width + Height");

            Assert.AreEqual(2, variables.Count);
            Assert.IsTrue(variables.Contains("Width"));
            Assert.IsTrue(variables.Contains("Height"));
        }

        [TestMethod]
        public void EvaluateExtendedMathFunctions()
        {
            Assert.AreEqual(25d, ExpressionEngine.Evaluate("clamp(30, 10, 25)").RawValue);
            Assert.AreEqual(10d, ExpressionEngine.Evaluate("clamp(5, 10, 25)").RawValue);
            Assert.AreEqual(5d, ExpressionEngine.Evaluate("hypot(3, 4)").RawValue);
            Assert.AreEqual(45d, (double)ExpressionEngine.Evaluate("atan2(10, 10)").RawValue, 1e-6);
            Assert.AreEqual(15d, (double)ExpressionEngine.Evaluate("lerp(10, 20, 0.5)").RawValue, 1e-6);
            Assert.AreEqual(1d, (double)ExpressionEngine.Evaluate("mod(10, 3)").RawValue, 1e-6);
            Assert.AreEqual(System.Math.PI, (double)ExpressionEngine.Evaluate("pi()").RawValue, 1e-9);
            Assert.AreEqual(System.Math.E, (double)ExpressionEngine.Evaluate("e()").RawValue, 1e-9);
            Assert.AreEqual(100d, ExpressionEngine.Evaluate("iff(true, 100, 200)").RawValue);
        }

        [TestMethod]
        public void EvaluateExtendedStringFunctions()
        {
            Assert.AreEqual(5, ExpressionEngine.Evaluate("len(\"Hello\")").RawValue);
            Assert.AreEqual("HELLO", ExpressionEngine.Evaluate("upper(\"hello\")").RawValue);
            Assert.AreEqual("hello", ExpressionEngine.Evaluate("lower(\"HELLO\")").RawValue);
            Assert.AreEqual("trimmed", ExpressionEngine.Evaluate("trim(\"  trimmed  \")").RawValue);
            Assert.AreEqual(true, ExpressionEngine.Evaluate("contains(\"foobar\", \"bar\")").RawValue);
            Assert.AreEqual("cad_model", ExpressionEngine.Evaluate("replace(\"cad-model\", \"-\", \"_\")").RawValue);
            Assert.AreEqual(true, ExpressionEngine.Evaluate("startswith(\"pipe-100\", \"pipe\")").RawValue);
            Assert.AreEqual(true, ExpressionEngine.Evaluate("endswith(\"pipe-100\", \"100\")").RawValue);
        }
    }
}
