namespace MyBlog.Application.Common;

/// <summary>An email could not be sent. The inner exception holds the SMTP, API or network error.</summary>
public class EmailSendException(Exception inner) : Exception("Sending email failed: " + inner.Message, inner);
