using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace TravelApp.API.DependencyInjection
{
    public static class OpenApiExtensions
    {
        public static void AddTravelAppOpenApi(this IServiceCollection services)
        {
            services.AddOpenApi(options =>
            {
                options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Components ??= new OpenApiComponents();
                    document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                    document.Components.SecuritySchemes["bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" };
                    document.Security ??= [];
                    document.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("bearer", document)] = [] });
                    return Task.CompletedTask;
                });
            });
        }

        public static void UseTravelAppOpenApi(this WebApplication app)
        {
            app.MapOpenApi().AllowAnonymous();
            app.MapScalarApiReference().AllowAnonymous();
        }
    }
}
