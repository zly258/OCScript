namespace ModelScript.Models.Results
{
    /// <summary>
    /// TreeView search result, used to show the hit count in the status bar.
    /// </summary>
    public sealed class TreeSearchResult
    {
        public int TotalCount { get; set; }

        public int MatchCount { get; set; }

        public bool HasKeyword { get; set; }

        public bool HasMatch
        {
            get { return !HasKeyword || MatchCount > 0; }
        }
    }
}

