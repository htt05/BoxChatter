namespace BoxChatter.Domain.Exceptions
{
    /// <summary>
    /// Base exception type for domain and application errors that map to HTTP status codes.
    /// </summary>
    public class AppException : Exception
    {
        /// <summary>
        /// Gets the HTTP status code associated with this exception.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AppException"/> class.
        /// </summary>
        /// <param name="message">The human-readable error message.</param>
        /// <param name="statusCode">The HTTP status code associated with the error.</param>
        public AppException(string message, int statusCode = 400)
            : base(message)
        {
            StatusCode = statusCode;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AppException"/> class with an inner exception.
        /// </summary>
        /// <param name="message">The human-readable error message.</param>
        /// <param name="innerException">The underlying exception that caused this error.</param>
        /// <param name="statusCode">The HTTP status code associated with the error.</param>
        public AppException(string message, Exception innerException, int statusCode = 400)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }
}
