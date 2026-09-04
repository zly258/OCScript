using System.Globalization;

namespace ModelScript.Expressions.Localization
{
    internal static class ExpressionText
    {
        private static bool IsChinese => string.Equals(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", System.StringComparison.OrdinalIgnoreCase);

        public static string EmptyExpression => IsChinese ? "表达式不能为空。" : "Expression cannot be empty.";
        public static string TrailingContent => IsChinese ? "表达式结尾存在无法解析的内容。" : "The expression contains unparsed trailing content.";
        public static string ConditionalMissingColon => IsChinese ? "三目表达式缺少冒号。" : "The conditional expression is missing ':'.";
        public static string MissingRightParenthesis => IsChinese ? "缺少右括号。" : "Missing closing parenthesis.";
        public static string ExpectedValue => IsChinese ? "缺少数字、变量或左括号。" : "Expected a number, variable, or opening parenthesis.";
        public static string FunctionSeparatorExpected => IsChinese ? "函数参数之间缺少逗号或右括号。" : "Expected ',' or ')' between function arguments.";
        public static string UnaryMinusNumeric => IsChinese ? "一元负号只支持数值。" : "Unary minus requires a numeric value.";
        public static string UnaryPlusNumeric => IsChinese ? "一元正号只支持数值。" : "Unary plus requires a numeric value.";
        public static string LeftNotNumeric => IsChinese ? "左侧表达式不是有效数值。" : "The left operand is not numeric.";
        public static string RightNotNumeric => IsChinese ? "右侧表达式不是有效数值。" : "The right operand is not numeric.";
        public static string DivisionByZero => IsChinese ? "除数不能为 0。" : "Division by zero is not allowed.";
        public static string ModuloByZero => IsChinese ? "取模除数不能为 0。" : "Modulo by zero is not allowed.";
        public static string InvalidBracket => IsChinese ? "表达式中包含非法括号字符，请使用英文括号。" : "The expression contains an invalid bracket character. Use standard ASCII parentheses.";
        public static string SingleEqual => IsChinese ? "非法字符：=。判断相等请使用 ==。" : "Invalid '='. Use '==' for equality.";
        public static string SingleAnd => IsChinese ? "非法字符：&。逻辑与请使用 &&。" : "Invalid '&'. Use '&&' for logical AND.";
        public static string SingleOr => IsChinese ? "非法字符：|。逻辑或请使用 ||。" : "Invalid '|'. Use '||' for logical OR.";
        public static string UnterminatedString => IsChinese ? "字符串缺少结束引号。" : "The string literal is missing its closing quote.";
        public static string SqrtNonNegative => IsChinese ? "sqrt 的参数不能小于 0。" : "sqrt requires a non-negative argument.";
        public static string FunctionArgumentNumeric => IsChinese ? "函数参数必须是数值。" : "Function arguments must be numeric.";
        public static string IntegerConversionFailed => IsChinese ? "int 的参数必须是有效整数。" : "int requires a valid integer value.";
        public static string IndexMustBeInteger => IsChinese ? "索引必须是整数。" : "The index must be an integer.";
        public static string IndexOutOfRange => IsChinese ? "索引超出有效范围。" : "The index is out of range.";
        public static string SplitSeparatorEmpty => IsChinese ? "split 的分隔符不能为空。" : "split requires a non-empty separator.";
        public static string NumericResultMustBeFinite => IsChinese ? "表达式结果必须是有限数值。" : "The expression result must be a finite numeric value.";
        public static string RoundDigitsRange => IsChinese ? "round 的小数位数必须是 0 到 15 的整数。" : "round digits must be an integer from 0 to 15.";

        public static string InvalidNumber(string value) => IsChinese ? "数字格式不正确：" + value : "Invalid number: " + value;
        public static string UnknownFunction(string name) => IsChinese ? "未知函数：" + name : "Unknown function: " + name;
        public static string UnknownVariable(string name) => IsChinese ? "未知变量：" + name : "Unknown variable: " + name;
        public static string UnknownOperator(string op) => IsChinese ? "未知运算符：" + op : "Unknown operator: " + op;
        public static string InvalidCharacter(char value) => IsChinese ? "非法字符：" + value : "Invalid character: " + value;
        public static string AtPosition(int position, string message) => IsChinese ? "位置 " + position + "：" + message : "Position " + position + ": " + message;
        public static string ArgumentCount(string name, int count) => IsChinese ? name + " 需要 " + count + " 个参数。" : name + " requires " + count + " argument(s).";
        public static string ArgumentRange(string name, int min, int max) => IsChinese ? name + " 需要 " + min + " 到 " + max + " 个参数。" : name + " requires " + min + " to " + max + " arguments.";
    }
}
