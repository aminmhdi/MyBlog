namespace MyBlog.Application.Common;

/// <summary>A business-rule violation whose message is safe to show to the user.</summary>
public class ValidationException(string message) : Exception(message);
