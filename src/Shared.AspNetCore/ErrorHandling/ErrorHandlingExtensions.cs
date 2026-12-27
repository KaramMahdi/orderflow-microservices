using Domain.Shared.Layer.Errors;
using Domain.Shared.Layer.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.AspNetCore.ErrorHandling;

/// <summary>The one error handler of every host (golden rule 20, ADR-0021).</summary>
public static class ErrorHandlingExtensions
{
    /// <summary>
    /// Adds the error handler. The host also registers an <see cref="IMessageProvider"/>, the request context
    /// and the <see cref="IExceptionMapper"/> of each layer that has one.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configuration">The configuration that holds <see cref="ErrorHandlingOptions.SectionName"/>.</param>
    public static IServiceCollection AddSharedErrorHandling(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<ErrorHandlingOptions>().Bind(configuration.GetSection(ErrorHandlingOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<ErrorMessageReader>();
        services.AddSingleton<ErrorResponseWriter>();
        services.AddSingleton<IExceptionMapper, FrameworkExceptionMapper>();
        services.AddExceptionHandler<SharedExceptionHandler>();

        // Controllers answer with a bare status instead of a ProblemDetails, so the status-code handling writes the
        // ErrorDto. PostConfigure, because AddControllers sets its own defaults.
        services.PostConfigure<ApiBehaviorOptions>(options =>
        {
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = _ => new BadRequestResult();
        });

        return services;
    }

    /// <summary>
    /// Handles the exceptions and the bare status codes (401, 403, 404 and others) of everything after it. The
    /// request context and the request log come before it.
    /// </summary>
    /// <param name="app">The application.</param>
    public static IApplicationBuilder UseSharedErrorHandling(this IApplicationBuilder app)
    {
        // The empty options only say that there is no error page: SharedExceptionHandler handles everything.
        app.UseExceptionHandler(_ => { });
        app.UseStatusCodePages(WriteStatusCodeAsync);

        return app;
    }

    private static Task WriteStatusCodeAsync(StatusCodeContext context)
    {
        var code = (ErrorCode)context.HttpContext.Response.StatusCode;

        // A status that is no ErrorCode, for example 405, keeps its empty body: ADR-0021 fixes the list of codes.
        return Enum.IsDefined(code)
            ? context.HttpContext.RequestServices.GetRequiredService<ErrorResponseWriter>()
                .WriteAsync(context.HttpContext, code, CommonMessageKeys.ForCode(code), args: [], exception: null)
            : Task.CompletedTask;
    }
}
