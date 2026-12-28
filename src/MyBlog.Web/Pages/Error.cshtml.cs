using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MyBlog.Application.Common;

namespace MyBlog.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel(ILogger<ErrorModel> log) : PageModel
{
    public string Message { get; private set; } = "";

    /// <summary>Shown to the visitor and written to the log, to find the full exception.</summary>
    public string Reference => HttpContext.TraceIdentifier;

    public void OnGet()
    {
        var failure = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        Message = ErrorMessage.For(failure?.Error);
        if (failure is not null)
            log.LogError(failure.Error, "Reference {Reference}: {Path} failed", Reference, failure.Path);
    }
}
