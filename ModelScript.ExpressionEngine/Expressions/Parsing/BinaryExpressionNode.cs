using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using System;
using System.Collections.Generic;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Binary operation node supporting arithmetic, comparison, and logical operations.
    /// </summary>
    public sealed class BinaryExpressionNode : ExpressionNode
    {
        private const double TrueValue = 1.0;
        private const double FalseValue = 0.0;
        private readonly string _operator;
        private readonly ExpressionNode _left;
        private readonly ExpressionNode _right;

        public BinaryExpressionNode(string operatorText, ExpressionNode left, ExpressionNode right)
        {
            _operator = operatorText;
            _left = left;
            _right = right;
        }

        public override object Evaluate(ExpressionEvaluationContext context)
        {
            if (_operator == "&&")
            {
                return ExpressionValueUtility.IsTrue(_left.Evaluate(context)) && ExpressionValueUtility.IsTrue(_right.Evaluate(context)) ? TrueValue : FalseValue;
            }

            if (_operator == "||")
            {
                return ExpressionValueUtility.IsTrue(_left.Evaluate(context)) || ExpressionValueUtility.IsTrue(_right.Evaluate(context)) ? TrueValue : FalseValue;
            }

            object leftValue = _left.Evaluate(context);
            object rightValue = _right.Evaluate(context);

            switch (_operator)
            {
                case "+":
                    return ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric)
                        + ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric);
                case "-":
                    return ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric)
                        - ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric);
                case "*":
                    return ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric)
                        * ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric);
                case "/":
                    double divisor = ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric);
                    if (Math.Abs(divisor) < 1e-12)
                    {
                        throw new DivideByZeroException(ExpressionText.DivisionByZero);
                    }
                    return ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric) / divisor;
                case "%":
                    double moduloDivisor = ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric);
                    if (Math.Abs(moduloDivisor) < 1e-12)
                    {
                        throw new DivideByZeroException(ExpressionText.ModuloByZero);
                    }
                    return ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric) % moduloDivisor;
                case "^":
                    return Math.Pow(
                        ExpressionValueUtility.ConvertToDouble(leftValue, ExpressionText.LeftNotNumeric),
                        ExpressionValueUtility.ConvertToDouble(rightValue, ExpressionText.RightNotNumeric));
                case ">":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) > 0 ? TrueValue : FalseValue;
                case ">=":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) >= 0 ? TrueValue : FalseValue;
                case "<":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) < 0 ? TrueValue : FalseValue;
                case "<=":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) <= 0 ? TrueValue : FalseValue;
                case "==":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) == 0 ? TrueValue : FalseValue;
                case "!=":
                    return ExpressionValueUtility.Compare(leftValue, rightValue) != 0 ? TrueValue : FalseValue;
                default:
                    throw new InvalidOperationException(ExpressionText.UnknownOperator(_operator));
            }
        }

        public override void CollectVariables(ISet<string> variables)
        {
            _left.CollectVariables(variables);
            _right.CollectVariables(variables);
        }
    }
}
