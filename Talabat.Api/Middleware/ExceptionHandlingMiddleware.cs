using Microsoft.AspNetCore.Mvc;
using Talabat.Api.Helpers;

namespace Talabat.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                logger.LogError(ex, "Exception after response started; cannot write error body.");
                throw;
            }

            var (status, title, detail) = ex switch
            {
                NotFoundException    => (StatusCodes.Status404NotFound, "Not Found", ex.Message),
                BadRequestException  => (StatusCodes.Status400BadRequest, "Bad Request", ex.Message),
                ForbiddenException   => (StatusCodes.Status403Forbidden, "Forbidden", ex.Message),
                _                    => (StatusCodes.Status500InternalServerError, "Server Error",
                                         "An unexpected error occurred.")
            };

            if (status == StatusCodes.Status500InternalServerError)
                logger.LogError(ex, "Unhandled exception");

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            };

            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null,
                "application/problem+json");
        }
    }
}