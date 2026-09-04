using System;

namespace ModelScript.Scripting.Common
{
    /// <summary>Validation metadata for numeric expression-backed properties.</summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class NumericValueConstraintAttribute : Attribute
    {
        public NumericValueConstraintAttribute(double minimum)
        {
            Minimum = minimum;
        }

        public double Minimum { get; }

        public bool IntegerOnly { get; set; }
    }
}
