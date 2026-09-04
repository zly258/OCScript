using System;
using System.Collections.Generic;

namespace ModelScript.Scripting.Common
{
    /// <summary>
    /// Natural-order sort for names that contain digits, e.g. A2 comes before A10.
    /// </summary>
    public sealed class FileNameComparer : IComparer<string>
    {
        public int Compare(string left, string right)
        {
            if (ReferenceEquals(left, right)) return 0;
            if (left is null) return -1;
            if (right is null) return 1;

            int i = 0;
            int j = 0;
            while (i < left.Length && j < right.Length)
            {
                if (char.IsDigit(left[i]) && char.IsDigit(right[j]))
                {
                    int leftStart = i;
                    int rightStart = j;
                    while (i < left.Length && char.IsDigit(left[i])) i++;
                    while (j < right.Length && char.IsDigit(right[j])) j++;

                    while (leftStart < i - 1 && left[leftStart] == '0') leftStart++;
                    while (rightStart < j - 1 && right[rightStart] == '0') rightStart++;

                    int leftDigits = i - leftStart;
                    int rightDigits = j - rightStart;
                    if (leftDigits != rightDigits)
                        return leftDigits.CompareTo(rightDigits);

                    for (int offset = 0; offset < leftDigits; offset++)
                    {
                        int digitCompare = left[leftStart + offset].CompareTo(right[rightStart + offset]);
                        if (digitCompare != 0)
                            return digitCompare;
                    }
                    continue;
                }

                int charCompare = char.ToUpperInvariant(left[i]).CompareTo(char.ToUpperInvariant(right[j]));
                if (charCompare != 0)
                    return charCompare;
                i++;
                j++;
            }

            return left.Length.CompareTo(right.Length);
        }
    }
}
