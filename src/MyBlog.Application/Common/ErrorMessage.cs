using System.Data.Common;

namespace MyBlog.Application.Common;

/// <summary>Turns an exception into a short message that is safe to show to any visitor.</summary>
public static class ErrorMessage
{
    public static string For(Exception? error)
    {
        for (var e = error; e is not null; e = e.InnerException)
            switch (e)
            {
                case ValidationException:
                    return e.Message;
                case EmailSendException:
                    return "The email couldn't be sent. If you were signing up, your account was still created, so don't sign up again. "
                         + "Later, choose \"Get a new link\" on the sign-in page.";
                case DbException:
                    return "The site can't use its database right now. Please try again in a few minutes.";
            }
        return "An unexpected error stopped your request. Please try again in a moment.";
    }
}
