using EventPlatform.Models.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EventPlatform.Api.Filters;

public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case BusinessException ex:
                context.Result = new BadRequestObjectResult(new { message = ex.Message, fieldErrors = ex.FieldErrors });
                context.ExceptionHandled = true;
                break;

            case NotFoundException ex:
                context.Result = new NotFoundObjectResult(new { message = ex.Message });
                context.ExceptionHandled = true;
                break;
        }
    }
}
