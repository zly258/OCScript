using ModelScript.Expressions.Localization;
using ModelScript.Expressions.Evaluation;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ModelScript.Expressions.Tokenizing
{
    /// <summary>
    /// Splits an expression string into lexical tokens.
    /// </summary>
    public sealed class ExpressionTokenizer
    {
        private readonly string _expression;
        private readonly List<ExpressionDiagnostic> _diagnostics;
        private int _position;

        public ExpressionTokenizer(string expression)
        {
            _expression = expression ?? string.Empty;
            _diagnostics = new List<ExpressionDiagnostic>();
        }

        public List<ExpressionDiagnostic> Diagnostics
        {
            get { return _diagnostics; }
        }

        public List<ExpressionToken> Tokenize()
        {
            List<ExpressionToken> tokens = new List<ExpressionToken>();

            while (_position < _expression.Length)
            {
                char current = _expression[_position];

                if (char.IsWhiteSpace(current))
                {
                    _position++;
                    continue;
                }

                if (IsChineseBracket(current))
                {
                    _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.InvalidBracket, _position));
                    _position++;
                    continue;
                }

                if (char.IsDigit(current) || current == '.')
                {
                    tokens.Add(ReadNumber());
                    continue;
                }

                if (current == '"' || current == '\'')
                {
                    tokens.Add(ReadString());
                    continue;
                }

                if (char.IsLetter(current) || current == '_' || current > 127)
                {
                    tokens.Add(ReadIdentifier());
                    continue;
                }

                switch (current)
                {
                    case '+': tokens.Add(new ExpressionToken(ExpressionTokenType.Plus, "+", _position)); _position++; break;
                    case '-': tokens.Add(new ExpressionToken(ExpressionTokenType.Minus, "-", _position)); _position++; break;
                    case '*': tokens.Add(new ExpressionToken(ExpressionTokenType.Multiply, "*", _position)); _position++; break;
                    case '/': tokens.Add(new ExpressionToken(ExpressionTokenType.Divide, "/", _position)); _position++; break;
                    case '%': tokens.Add(new ExpressionToken(ExpressionTokenType.Modulo, "%", _position)); _position++; break;
                    case '^': tokens.Add(new ExpressionToken(ExpressionTokenType.Power, "^", _position)); _position++; break;
                    case '(':
                        tokens.Add(new ExpressionToken(ExpressionTokenType.LeftParenthesis, "(", _position));
                        _position++;
                        break;
                    case ')':
                        tokens.Add(new ExpressionToken(ExpressionTokenType.RightParenthesis, ")", _position));
                        _position++;
                        break;
                    case ',':
                        tokens.Add(new ExpressionToken(ExpressionTokenType.Comma, ",", _position));
                        _position++;
                        break;
                    case '?':
                        tokens.Add(new ExpressionToken(ExpressionTokenType.Question, "?", _position));
                        _position++;
                        break;
                    case ':':
                        tokens.Add(new ExpressionToken(ExpressionTokenType.Colon, ":", _position));
                        _position++;
                        break;
                    case '>':
                        tokens.Add(ReadTwoCharToken('=', ExpressionTokenType.GreaterThanOrEqual, ExpressionTokenType.GreaterThan, ">=", ">"));
                        break;
                    case '<':
                        tokens.Add(ReadTwoCharToken('=', ExpressionTokenType.LessThanOrEqual, ExpressionTokenType.LessThan, "<=", "<"));
                        break;
                    case '=':
                        if (PeekNext() == '=')
                        {
                            tokens.Add(new ExpressionToken(ExpressionTokenType.Equal, "==", _position));
                            _position += 2;
                        }
                        else
                        {
                            _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.SingleEqual, _position));
                            _position++;
                        }
                        break;
                    case '!':
                        if (PeekNext() == '=')
                        {
                            tokens.Add(new ExpressionToken(ExpressionTokenType.NotEqual, "!=", _position));
                            _position += 2;
                        }
                        else
                        {
                            tokens.Add(new ExpressionToken(ExpressionTokenType.LogicalNot, "!", _position));
                            _position++;
                        }
                        break;
                    case '&':
                        if (PeekNext() == '&')
                        {
                            tokens.Add(new ExpressionToken(ExpressionTokenType.LogicalAnd, "&&", _position));
                            _position += 2;
                        }
                        else
                        {
                            _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.SingleAnd, _position));
                            _position++;
                        }
                        break;
                    case '|':
                        if (PeekNext() == '|')
                        {
                            tokens.Add(new ExpressionToken(ExpressionTokenType.LogicalOr, "||", _position));
                            _position += 2;
                        }
                        else
                        {
                            _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.SingleOr, _position));
                            _position++;
                        }
                        break;
                    default:
                        _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.InvalidCharacter(current), _position));
                        _position++;
                        break;
                }
            }

            tokens.Add(new ExpressionToken(ExpressionTokenType.End, string.Empty, _position));
            return tokens;
        }

        private ExpressionToken ReadTwoCharToken(char secondChar, ExpressionTokenType twoCharType, ExpressionTokenType oneCharType, string twoCharText, string oneCharText)
        {
            int start = _position;
            if (PeekNext() == secondChar)
            {
                _position += 2;
                return new ExpressionToken(twoCharType, twoCharText, start);
            }

            _position++;
            return new ExpressionToken(oneCharType, oneCharText, start);
        }

        private char PeekNext()
        {
            int next = _position + 1;
            return next < _expression.Length ? _expression[next] : '\0';
        }

        private ExpressionToken ReadNumber()
        {
            int start = _position;
            bool hasDot = false;

            while (_position < _expression.Length)
            {
                char current = _expression[_position];
                if (current == '.')
                {
                    if (hasDot)
                    {
                        break;
                    }
                    hasDot = true;
                    _position++;
                    continue;
                }

                if (current == 'e' || current == 'E')
                {
                    _position++;
                    if (_position < _expression.Length && (_expression[_position] == '+' || _expression[_position] == '-'))
                    {
                        _position++;
                    }
                    while (_position < _expression.Length && char.IsDigit(_expression[_position]))
                    {
                        _position++;
                    }
                    break;
                }

                if (!char.IsDigit(current))
                {
                    break;
                }

                _position++;
            }

            string text = _expression.Substring(start, _position - start);
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.InvalidNumber(text), start));
            }

            return new ExpressionToken(ExpressionTokenType.Number, text, start);
        }

        private ExpressionToken ReadString()
        {
            int start = _position;
            char quote = _expression[_position++];
            StringBuilder builder = new StringBuilder();

            while (_position < _expression.Length)
            {
                char current = _expression[_position++];
                if (current == '\\' && _position < _expression.Length)
                {
                    char escaped = _expression[_position++];
                    switch (escaped)
                    {
                        case '\\':
                        case '\'':
                        case '"':
                            builder.Append(escaped);
                            break;
                        case 'n':
                            builder.Append('\n');
                            break;
                        case 'r':
                            builder.Append('\r');
                            break;
                        case 't':
                            builder.Append('\t');
                            break;
                        default:
                            builder.Append(escaped);
                            break;
                    }
                    continue;
                }

                if (current == quote)
                {
                    return new ExpressionToken(ExpressionTokenType.String, builder.ToString(), start);
                }

                builder.Append(current);
            }

            _diagnostics.Add(new ExpressionDiagnostic(ExpressionText.UnterminatedString, start));
            return new ExpressionToken(ExpressionTokenType.String, builder.ToString(), start);
        }

        private ExpressionToken ReadIdentifier()
        {
            int start = _position;

            while (_position < _expression.Length)
            {
                char current = _expression[_position];
                if (!(char.IsLetterOrDigit(current) || current == '_' || current > 127))
                {
                    break;
                }

                _position++;
            }

            string text = _expression.Substring(start, _position - start);
            string lowerText = text.ToLowerInvariant();
            if (lowerText == "and")
            {
                return new ExpressionToken(ExpressionTokenType.LogicalAnd, text, start);
            }
            if (lowerText == "or")
            {
                return new ExpressionToken(ExpressionTokenType.LogicalOr, text, start);
            }
            if (lowerText == "not")
            {
                return new ExpressionToken(ExpressionTokenType.LogicalNot, text, start);
            }

            return new ExpressionToken(ExpressionTokenType.Identifier, text, start);
        }

        private static bool IsChineseBracket(char value)
        {
            return value == '（' || value == '）' || value == '【' || value == '】' || value == '《' || value == '》' || value == '｛' || value == '｝';
        }
    }
}
