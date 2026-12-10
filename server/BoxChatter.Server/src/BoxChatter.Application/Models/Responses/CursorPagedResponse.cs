namespace BoxChatter.Application.Models.Responses
{
    /// <summary>
    /// Standard cursor-paginated response envelope.
    /// </summary>
    /// <typeparam name="T">The item type in the page.</typeparam>
    public class CursorPagedResponse<T>
    {
        /// <summary>
        /// Gets or sets the items in the current page.
        /// </summary>
        public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();

        /// <summary>
        /// Gets or sets the opaque cursor to fetch the next page, or <c>null</c> if no more items exist.
        /// </summary>
        public string? NextCursor { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether additional items exist after this page.
        /// </summary>
        public bool HasMore { get; set; }
    }
}
