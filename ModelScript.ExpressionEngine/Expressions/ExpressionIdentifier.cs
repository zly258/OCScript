using System;
using System.Text;

namespace ModelScript.Expressions
{
    /// <summary>
    /// Expression-language identifier rules and identifier-safe text rewriting.
    /// String literals are never modified.
    /// </summary>
    public static class ExpressionIdentifier
    {
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            string value = name.Trim();
            if (!string.Equals(value, name, StringComparison.Ordinal))
                return false;
            if (!(char.IsLetter(value[0]) || value[0] == '_'))
                return false;

            for (int i = 1; i < value.Length; i++)
            {
                if (!(char.IsLetterOrDigit(value[i]) || value[i] == '_'))
                    return false;
            }

            return !string.Equals(value, "and", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "or", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "not", StringComparison.OrdinalIgnoreCase);
        }

        public static int CountReferences(string expression, string identifier)
        {
            if (string.IsNullOrEmpty(expression) || string.IsNullOrWhiteSpace(identifier))
                return 0;

            Scan(expression, identifier, null, out int count);
            return count;
        }

        public static string ReplaceReferences(string expression, string identifier, string replacement, out int replacementCount)
        {
            replacementCount = 0;
            if (string.IsNullOrEmpty(expression) || string.IsNullOrWhiteSpace(identifier) || replacement == null)
                return expression;

            return Scan(expression, identifier, replacement, out replacementCount);
        }

        private static string Scan(string expression, string identifier, string replacement, out int matchCount)
        {
            matchCount = 0;
            StringBuilder builder = replacement == null ? null : new StringBuilder(expression.Length);
            char quote = '\0';

            for (int i = 0; i < expression.Length;)
            {
                char current = expression[i];

                if (quote != '\0')
                {
                    builder?.Append(current);
                    if (current == '\\' && i + 1 < expression.Length)
                    {
                        builder?.Append(expression[i + 1]);
                        i += 2;
                        continue;
                    }

                    if (current == quote)
                        quote = '\0';

                    i++;
                    continue;
                }

                if (current == '\'' || current == '"')
                {
                    quote = current;
                    builder?.Append(current);
                    i++;
                    continue;
                }

                if (IsExpressionIdentifierStart(current))
                {
                    int start = i++;
                    while (i < expression.Length && IsExpressionIdentifierPart(expression[i]))
                        i++;

                    string token = expression.Substring(start, i - start);
                    if (string.Equals(token, identifier, StringComparison.OrdinalIgnoreCase))
                    {
                        matchCount++;
                        builder?.Append(replacement);
                    }
                    else
                    {
                        builder?.Append(token);
                    }
                    continue;
                }

                builder?.Append(current);
                i++;
            }

            return builder == null ? expression : builder.ToString();
        }

        private static bool IsExpressionIdentifierStart(char value) =>
            char.IsLetter(value) || value == '_' || value > 127;

        private static bool IsExpressionIdentifierPart(char value) =>
            char.IsLetterOrDigit(value) || value == '_' || value > 127;
    }
}
