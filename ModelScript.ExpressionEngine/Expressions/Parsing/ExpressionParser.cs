using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using ModelScript.Expressions.Functions;
using ModelScript.Expressions.Tokenizing;
using System.Collections.Generic;
using System.Globalization;

namespace ModelScript.Expressions.Parsing
{
    /// <summary>
    /// Recursive-descent expression parser that converts tokens into a syntax tree.
    /// </summary>
    public sealed class ExpressionParser
    {
        private readonly List<ExpressionToken> _tokens;
        private readonly List<ExpressionDiagnostic> _diagnostics;
        private int _position;

        public ExpressionParser(List<ExpressionToken> tokens)
        {
            _tokens = tokens ?? new List<ExpressionToken>();
            _diagnostics = new List<ExpressionDiagnostic>();
        }

        public List<ExpressionDiagnostic> Diagnostics
        {
            get { return _diagnostics; }
        }

        public ExpressionNode Parse()
        {
            ExpressionNode expression = ParseExpression();
            if (Current.Type != ExpressionTokenType.End)
            {
                _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.TrailingContent, Current.Position));
            }

            return expression;
        }

        private ExpressionNode ParseExpression()
        {
            return ParseConditional();
        }

        private ExpressionNode ParseConditional()
        {
            ExpressionNode condition = ParseLogicalOr();
            if (Current.Type != ExpressionTokenType.Question)
            {
                return condition;
            }

            MoveNext();
            ExpressionNode trueExpression = ParseExpression();
            if (Current.Type != ExpressionTokenType.Colon)
            {
                _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.ConditionalMissingColon, Current.Position));
                return condition;
            }

            MoveNext();
            ExpressionNode falseExpression = ParseExpression();
            return new ConditionalExpressionNode(condition, trueExpression, falseExpression);
        }

        private ExpressionNode ParseLogicalOr()
        {
            ExpressionNode left = ParseLogicalAnd();
            while (Current.Type == ExpressionTokenType.LogicalOr)
            {
                MoveNext();
                ExpressionNode right = ParseLogicalAnd();
                left = new BinaryExpressionNode("||", left, right);
            }

            return left;
        }

        private ExpressionNode ParseLogicalAnd()
        {
            ExpressionNode left = ParseEquality();
            while (Current.Type == ExpressionTokenType.LogicalAnd)
            {
                MoveNext();
                ExpressionNode right = ParseEquality();
                left = new BinaryExpressionNode("&&", left, right);
            }

            return left;
        }

        private ExpressionNode ParseEquality()
        {
            ExpressionNode left = ParseComparison();
            while (Current.Type == ExpressionTokenType.Equal || Current.Type == ExpressionTokenType.NotEqual)
            {
                ExpressionToken operatorToken = Current;
                MoveNext();
                ExpressionNode right = ParseComparison();
                left = new BinaryExpressionNode(operatorToken.Type == ExpressionTokenType.Equal ? "==" : "!=", left, right);
            }

            return left;
        }

        private ExpressionNode ParseComparison()
        {
            ExpressionNode left = ParseAdditive();
            while (Current.Type == ExpressionTokenType.GreaterThan
                || Current.Type == ExpressionTokenType.GreaterThanOrEqual
                || Current.Type == ExpressionTokenType.LessThan
                || Current.Type == ExpressionTokenType.LessThanOrEqual)
            {
                ExpressionToken operatorToken = Current;
                MoveNext();
                ExpressionNode right = ParseAdditive();
                left = new BinaryExpressionNode(operatorToken.Text, left, right);
            }

            return left;
        }

        private ExpressionNode ParseAdditive()
        {
            ExpressionNode left = ParseMultiplicative();

            while (Current.Type == ExpressionTokenType.Plus || Current.Type == ExpressionTokenType.Minus)
            {
                ExpressionToken operatorToken = Current;
                MoveNext();
                ExpressionNode right = ParseMultiplicative();
                left = new BinaryExpressionNode(operatorToken.Type == ExpressionTokenType.Plus ? "+" : "-", left, right);
            }

            return left;
        }

        private ExpressionNode ParseMultiplicative()
        {
            ExpressionNode left = ParsePower();

            while (Current.Type == ExpressionTokenType.Multiply
                || Current.Type == ExpressionTokenType.Divide
                || Current.Type == ExpressionTokenType.Modulo)
            {
                ExpressionToken operatorToken = Current;
                MoveNext();
                ExpressionNode right = ParsePower();
                left = new BinaryExpressionNode(operatorToken.Text, left, right);
            }

            return left;
        }

        private ExpressionNode ParsePower()
        {
            ExpressionNode left = ParseUnary();
            if (Current.Type == ExpressionTokenType.Power)
            {
                MoveNext();
                ExpressionNode right = ParsePower();
                return new BinaryExpressionNode("^", left, right);
            }

            return left;
        }

        private ExpressionNode ParseUnary()
        {
            if (Current.Type == ExpressionTokenType.Plus || Current.Type == ExpressionTokenType.Minus || Current.Type == ExpressionTokenType.LogicalNot)
            {
                ExpressionToken operatorToken = Current;
                MoveNext();
                string operatorText = operatorToken.Type == ExpressionTokenType.LogicalNot ? "!" : operatorToken.Text;
                return new UnaryExpressionNode(operatorText, ParseUnary());
            }

            return ParsePrimary();
        }

        private ExpressionNode ParsePrimary()
        {
            ExpressionToken token = Current;

            if (token.Type == ExpressionTokenType.Number)
            {
                MoveNext();
                double value;
                if (!double.TryParse(token.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.InvalidNumber(token.Text), token.Position));
                }
                return new NumberExpressionNode(value);
            }

            if (token.Type == ExpressionTokenType.String)
            {
                MoveNext();
                return new StringExpressionNode(token.Text);
            }

            if (token.Type == ExpressionTokenType.Identifier)
            {
                MoveNext();
                if (Current.Type == ExpressionTokenType.LeftParenthesis)
                {
                    return ParseFunctionCall(token);
                }

                return new VariableExpressionNode(token.Text);
            }

            if (token.Type == ExpressionTokenType.LeftParenthesis)
            {
                MoveNext();
                ExpressionNode expression = ParseExpression();
                if (Current.Type != ExpressionTokenType.RightParenthesis)
                {
                    _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.MissingRightParenthesis, Current.Position));
                }
                else
                {
                    MoveNext();
                }
                return expression;
            }

            _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.ExpectedValue, token.Position));
            MoveNext();
            return new NumberExpressionNode(0);
        }

        private FunctionExpressionNode ParseFunctionCall(ExpressionToken nameToken)
        {
            if (!ExpressionFunctionRegistry.IsFunctionName(nameToken.Text))
            {
                _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.UnknownFunction(nameToken.Text), nameToken.Position));
            }

            MoveNext();
            List<ExpressionNode> arguments = new List<ExpressionNode>();

            if (Current.Type == ExpressionTokenType.RightParenthesis)
            {
                MoveNext();
                return new FunctionExpressionNode(nameToken.Text, arguments);
            }

            while (Current.Type != ExpressionTokenType.End)
            {
                arguments.Add(ParseExpression());

                if (Current.Type == ExpressionTokenType.Comma)
                {
                    MoveNext();
                    continue;
                }

                if (Current.Type == ExpressionTokenType.RightParenthesis)
                {
                    MoveNext();
                    break;
                }

                _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.FunctionSeparatorExpected, Current.Position));
                break;
            }

            return new FunctionExpressionNode(nameToken.Text, arguments);
        }

        private ExpressionToken Current
        {
            get
            {
                if (_position >= _tokens.Count)
                {
                    return new ExpressionToken(ExpressionTokenType.End, string.Empty, _tokens.Count == 0 ? 0 : _tokens[_tokens.Count - 1].Position);
                }

                return _tokens[_position];
            }
        }

        private void MoveNext()
        {
            if (_position < _tokens.Count)
            {
                _position++;
            }
        }
    }
}
