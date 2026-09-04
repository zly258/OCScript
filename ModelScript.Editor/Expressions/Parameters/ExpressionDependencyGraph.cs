using ModelScript.Expressions;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ModelScript.Expressions.Parameters
{
    /// <summary>Named-expression dependency graph check; detects cyclic dependencies only for the expression currently being edited.</summary>
    public static class ExpressionDependencyGraph
    {
        public static bool TryFindCycle(string currentName, string candidateExpression, IEnumerable<ScriptExpressionInfo> expressions, out string cycle)
        {
            cycle = string.Empty;
            if (string.IsNullOrWhiteSpace(currentName)) return false;
            string foundCycle = string.Empty;
            Dictionary<string, string> map = (expressions ?? Enumerable.Empty<ScriptExpressionInfo>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Expression ?? string.Empty, StringComparer.OrdinalIgnoreCase);
            map[currentName] = candidateExpression ?? string.Empty;

            HashSet<string> active = new(StringComparer.OrdinalIgnoreCase);
            HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
            List<string> stack = new();

            bool Visit(string name)
            {
                if (active.Contains(name))
                {
                    int index = stack.FindIndex(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase));
                    IEnumerable<string> chain = index >= 0 ? stack.Skip(index).Concat(new[] { name }) : stack.Concat(new[] { name });
                    foundCycle = string.Join(" → ", chain);
                    return true;
                }
                if (!visited.Add(name) || !map.TryGetValue(name, out string expression)) return false;
                active.Add(name);
                stack.Add(name);
                foreach (string variable in ExpressionEngine.GetVariables(expression))
                    if (map.ContainsKey(variable) && Visit(variable)) return true;
                stack.RemoveAt(stack.Count - 1);
                active.Remove(name);
                return false;
            }

            bool hasCycle = Visit(currentName);
            cycle = foundCycle;
            return hasCycle;
        }
    }
}
