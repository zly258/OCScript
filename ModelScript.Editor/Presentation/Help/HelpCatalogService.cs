using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Curves;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Commands.Profiles;
using ModelScript.Scripting.Commands.Solids;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Transforms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace ModelScript.Presentation.Help
{
    public enum HelpTopicKind
    {
        Function,
        Command
    }

    public sealed class HelpPropertyInfo
    {
        public HelpPropertyInfo(string name, string category, string description, bool expressionCapable)
        {
            Name = name ?? string.Empty;
            Category = category ?? string.Empty;
            Description = description ?? string.Empty;
            ExpressionCapable = expressionCapable;
        }

        public string Name { get; }
        public string Category { get; }
        public string Description { get; }
        public bool ExpressionCapable { get; }
    }

    public sealed class HelpTopic
    {
        public HelpTopic(HelpTopicKind kind, string category, string title, string body,
            IReadOnlyList<HelpPropertyInfo> properties = null, string keywords = null)
        {
            Kind = kind;
            Category = category ?? string.Empty;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
            Properties = properties ?? Array.Empty<HelpPropertyInfo>();
            Keywords = keywords ?? string.Empty;
        }

        public HelpTopicKind Kind { get; }
        public string Category { get; }
        public string Title { get; }
        public string Body { get; }
        public IReadOnlyList<HelpPropertyInfo> Properties { get; }
        public string Keywords { get; }
        public string SearchText => string.Join(" ", Category, Title, Body, Keywords,
            string.Join(" ", Properties.Select(x => x.Name + " " + x.Category + " " + x.Description)));
        public override string ToString() => Title;
    }

    public sealed class HelpSection
    {
        public HelpSection(string title, IReadOnlyList<HelpTopic> topics)
        {
            Title = title ?? string.Empty;
            Topics = topics ?? Array.Empty<HelpTopic>();
        }

        public string Title { get; }
        public IReadOnlyList<HelpTopic> Topics { get; }
    }

    public sealed class ExpressionFunctionHelp
    {
        public ExpressionFunctionHelp(string name, string signature, string example, string descriptionKey)
        {
            Name = name;
            Signature = signature;
            Example = example;
            DescriptionKey = descriptionKey;
        }

        public string Name { get; }
        public string Signature { get; }
        public string Example { get; }
        public string DescriptionKey { get; }
        public string Description => LanguageManager.Instance.GetString(DescriptionKey);
    }

    /// <summary>Single source for searchable in-application function and command documentation.</summary>
    public static class HelpCatalogService
    {
        private static readonly ExpressionFunctionHelp[] Functions =
        {
            new("min", "min(a,b)", "min(12, 8)", "ExprDesc_min"),
            new("max", "max(a,b)", "max(width, 100)", "ExprDesc_max"),
            new("abs", "abs(x)", "abs(offset)", "ExprDesc_abs"),
            new("round", "round(x) / round(x,digits)", "round(12.345, 2)", "ExprDesc_round"),
            new("ceil", "ceil(x)", "ceil(12.1)", "ExprDesc_ceil"),
            new("floor", "floor(x)", "floor(12.9)", "ExprDesc_floor"),
            new("sqrt", "sqrt(x)", "sqrt(25)", "ExprDesc_sqrt"),
            new("sin", "sin(degrees)", "sin(30)", "ExprDesc_sin"),
            new("cos", "cos(degrees)", "cos(60)", "ExprDesc_cos"),
            new("tan", "tan(degrees)", "tan(45)", "ExprDesc_tan"),
            new("sindeg", "sindeg(degrees)", "sindeg(30)", "ExprDesc_sindeg"),
            new("cosdeg", "cosdeg(degrees)", "cosdeg(60)", "ExprDesc_cosdeg"),
            new("tandeg", "tandeg(degrees)", "tandeg(45)", "ExprDesc_tandeg"),
            new("pow", "pow(a,b)", "pow(2, 3)", "ExprDesc_pow"),
            new("log", "log(x)", "log(e)", "ExprDesc_log"),
            new("log10", "log10(x)", "log10(100)", "ExprDesc_log10"),
            new("exp", "exp(x)", "exp(1)", "ExprDesc_exp"),
            new("asin", "asin(x)", "asin(0.5)", "ExprDesc_asin"),
            new("acos", "acos(x)", "acos(0.5)", "ExprDesc_acos"),
            new("atan", "atan(x)", "atan(1)", "ExprDesc_atan"),
            new("trunc", "trunc(x)", "trunc(12.9)", "ExprDesc_trunc"),
            new("sign", "sign(x)", "sign(-2)", "ExprDesc_sign"),
            new("if", "if(condition,a,b)", "if(width > 100, 20, 10)", "ExprDesc_if"),
            new("int", "int(x)", "int('12')", "ExprDesc_int"),
            new("double", "double(x)", "double('12.5')", "ExprDesc_double"),
            new("concat", "concat(a,b,separator)", "concat('A','B','-')", "ExprDesc_concat"),
            new("split", "split(value,separator,index)", "split('A-B-C','-',1)", "ExprDesc_split"),
            new("extract", "extract(value,index)", "extract('DN100 SCH40',0)", "ExprDesc_extract")
        };

        public static IReadOnlyList<ExpressionFunctionHelp> GetFunctions() => Functions;

        public static IReadOnlyList<HelpTopic> BuildTopics()
        {
            List<HelpTopic> topics = new()
            {
                new(HelpTopicKind.Function, T("Help_CategoryGettingStarted"), T("Help_OverviewTitle"), T("Help_OverviewBody"),
                    keywords: "expression parameter geometry value"),
                new(HelpTopicKind.Function, T("Help_CategoryExpressions"), T("Help_OperatorsTitle"), T("Help_OperatorsBody"),
                    keywords: "+ - * / % ^ > >= < <= == != && || ! ? :"),
                new(HelpTopicKind.Function, T("Help_CategoryExpressions"), T("Help_ConstantsTitle"), T("Help_ConstantsBody"),
                    keywords: "pi e true false string literal")
            };

            foreach (ExpressionFunctionHelp function in Functions)
            {
                string body = function.Signature + Environment.NewLine + Environment.NewLine
                    + function.Description + Environment.NewLine + Environment.NewLine
                    + T("Help_ExampleLabel") + ": " + function.Example;
                topics.Add(new HelpTopic(HelpTopicKind.Function, T("Help_CategoryFunctions"), function.Name, body,
                    keywords: function.Signature + " " + function.Example));
            }

            AddTypeTopics(topics, SupportedCommandCatalog.CommandTypes, false, T("Help_CategoryCommands"), "Help_CommandUsage", T("Help_CommonCommandNote"));
            AddTypeTopics(topics, SupportedCommandCatalog.TransformTypes, true, T("Help_CategoryTransforms"), "Help_TransformUsage", T("Help_CommonTransformNote"));
            return topics;
        }

        public static IReadOnlyList<HelpSection> BuildSections(IEnumerable<HelpTopic> source = null)
        {
            HelpTopic[] topics = (source ?? BuildTopics()).ToArray();
            return new[]
            {
                new HelpSection(T("Help_TreeFunctions"),
                    topics.Where(x => x.Kind == HelpTopicKind.Function).OrderBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase).ToArray()),
                new HelpSection(T("Help_TreeCommands"),
                    topics.Where(x => x.Kind == HelpTopicKind.Command).OrderBy(x => x.Category, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Title, StringComparer.CurrentCultureIgnoreCase).ToArray())
            };
        }

        private static void AddTypeTopics(List<HelpTopic> topics, IReadOnlyList<Type> types, bool transform,
            string category, string bodyKey, string fallbackNote)
        {
            foreach (Type type in types ?? Array.Empty<Type>())
            {
                CommandDescriptor descriptor = transform
                    ? ScriptCommandFactory.GetTransformDescriptor(type)
                    : ScriptCommandFactory.GetCommandDescriptor(type);
                object instance = transform
                    ? ScriptCommandFactory.CreateTransform(type)
                    : ScriptCommandFactory.CreateCommand(type);
                if (descriptor == null || instance == null) continue;

                string title = T(descriptor.DisplayNameKey);
                if (string.IsNullOrWhiteSpace(title) || string.Equals(title, descriptor.DisplayNameKey, StringComparison.Ordinal))
                    title = type.Name;

                string commonNote = ResolveCommonNote(instance, fallbackNote);
                string specificKey = "HelpCmd_" + type.Name;
                string specificNote = T(specificKey);
                string usageNote = string.Equals(specificNote, specificKey, StringComparison.Ordinal)
                    ? commonNote
                    : specificNote + Environment.NewLine + Environment.NewLine + commonNote;

                IReadOnlyList<HelpPropertyInfo> properties = BuildProperties(instance);
                string body = T(bodyKey, type.Name, usageNote, T("Help_PropertiesBelow"));
                topics.Add(new HelpTopic(HelpTopicKind.Command, category, title, body, properties,
                    type.Name + " " + string.Join(" ", properties.Select(x => x.Name)) + " " + usageNote));
            }
        }

        private static string ResolveCommonNote(object instance, string fallbackNote)
        {
            string categoryNote = instance switch
            {
                SolidCommand => T("Help_CommonSolidNote"),
                ShapeCommand => T("Help_CommonProfileNote"),
                LineCommand => T("Help_CommonCurveNote"),
                GroupCommand => T("Help_CommonGroupNote"),
                _ => string.Empty
            };
            return string.IsNullOrWhiteSpace(categoryNote)
                ? fallbackNote
                : categoryNote + Environment.NewLine + Environment.NewLine + fallbackNote;
        }

        private static IReadOnlyList<HelpPropertyInfo> BuildProperties(object instance)
        {
            List<HelpPropertyInfo> rows = new();
            foreach (PropertyDescriptor descriptor in TypeDescriptor.GetProperties(instance).Cast<PropertyDescriptor>()
                .Where(x => x.IsBrowsable)
                .OrderBy(x => x.Category, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.DisplayName, StringComparer.CurrentCultureIgnoreCase))
            {
                string category = string.IsNullOrWhiteSpace(descriptor.Category) ? descriptor.Name : descriptor.Category;
                bool expression = descriptor.Converter is ValueReferenceTypeConverter;
                string description = descriptor.Converter is ValueReferenceTypeConverter
                    ? T("Help_PropertyExpression", descriptor.DisplayName, category)
                    : T("Help_PropertyDirect", descriptor.DisplayName, category);
                rows.Add(new HelpPropertyInfo(descriptor.DisplayName, category, description, expression));
            }
            return rows;
        }

        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);
    }
}
