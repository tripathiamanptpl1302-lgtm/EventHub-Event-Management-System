using EventPlatform.Models.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EventPlatform.Web.Infrastructure;

public class WebExceptionFilter : IExceptionFilter
{
    private readonly Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionaryFactory _tempDataFactory;

    public WebExceptionFilter(Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionaryFactory tempDataFactory)
    {
        _tempDataFactory = tempDataFactory;
    }

    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case NotFoundException:
                context.Result = new NotFoundResult();
                context.ExceptionHandled = true;
                break;

            case BusinessException ex:
                var tempData = _tempDataFactory.GetTempData(context.HttpContext);
                tempData["Error"] = ex.Message;

                var referer = context.HttpContext.Request.Headers.Referer.ToString();
                var isLocal = Uri.TryCreate(referer, UriKind.Absolute, out var uri)
                              && uri.Host == context.HttpContext.Request.Host.Host;

                context.Result = new RedirectResult(isLocal ? uri!.PathAndQuery : "/");
                context.ExceptionHandled = true;
                break;
        }
    }
}
