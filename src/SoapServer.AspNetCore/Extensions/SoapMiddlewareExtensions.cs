using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace SoapServer.AspNetCore.Extensions;

public static class SoapMiddlewareExtensions
{
    public static IServiceCollection AddSoapMiddleware(this IServiceCollection serviceCollection)
    {
        /// <summary>For future service registrations; currently no registrations are required.</summary>
        return serviceCollection;
    }

    public static IApplicationBuilder UseSoapMiddleware<T>(this IApplicationBuilder builder, string url, SoapEncoderOptions encoderOptions) where T : class
    {
        return builder.UseMiddleware<SoapMiddleware<T>>(url, encoderOptions);
    }
}