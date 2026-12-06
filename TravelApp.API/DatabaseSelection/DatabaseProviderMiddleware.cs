using Microsoft.AspNetCore.Mvc;
using TravelApp.BusinessLogic.DatabaseSelection;

namespace TravelApp.API.DatabaseSelection
{
    /// <summary>Selects a provider per HTTP request, ready for a future frontend database selector.</summary>
    public class DatabaseProviderMiddleware
    {
        private string ProviderHeaderName = HeaderName_For_DatabaseProvider.Key;
        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;

        /// <summary>Initializes a new instance of the <see cref="DatabaseProviderMiddleware"/> class.</summary>
        /// <param name="next">The next middleware in the pipeline.</param>
        /// <param name="configuration">The application configuration used when the request does not select a provider.</param>
        public DatabaseProviderMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _configuration = configuration;
        }

        /// <summary>
        /// Selects the database provider for the request and invokes the next middleware when supported.
        /// </summary>
        /// <remarks>Requests targeting endpoints marked with <see cref="UseSqlDatabaseAttribute"/> use
        /// SQL. Otherwise, the provider is selected from the request header or configuration. Unknown providers result
        /// in a 400 response, and currently unsupported providers result in a 501 response.</remarks>
        /// <param name="context">The HTTP context for the current request.</param>
        /// <param name="selectedDatabaseProvider">The scoped database provider selection to update.</param>
        /// <returns>A task representing the asynchronous middleware operation.</returns>
        public async Task InvokeAsync(HttpContext context, SelectedDatabaseProvider selectedDatabaseProvider)
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<UseSqlDatabaseAttribute>() is not null)
            {
                selectedDatabaseProvider.Provider = DatabaseProviderTypes.Sql;
                await _next(context);
                return;
            }

            string selectedProvider = context.Request.Headers[ProviderHeaderName].ToString();
            if (string.IsNullOrWhiteSpace(selectedProvider))
            {
                selectedProvider = _configuration["Database:Provider"] ?? "Sql"; // Default to SQL if not specified in the Headers value or configuration
            }

            switch (selectedProvider.Trim().ToLowerInvariant())
            {
                case "sql":
                case "mssql":
                    selectedDatabaseProvider.Provider = DatabaseProviderTypes.Sql;
                    break;

                case "mongo":
                case "mongodb":
                    selectedDatabaseProvider.Provider = DatabaseProviderTypes.Mongo;
                    break;

                case "graph":
                case "neo4j":
                    selectedDatabaseProvider.Provider = DatabaseProviderTypes.Graph;
                    break;

                default:
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Title = "Bad Request", Detail = $"Unknown database provider '{selectedProvider}'.", Instance = context.Request.Path.Value });
                    return;
            }

            if (selectedDatabaseProvider.Provider != DatabaseProviderTypes.Sql)
            {
                context.Response.StatusCode = StatusCodes.Status501NotImplemented;
                await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = 501, Title = "Not Implemented", Detail = $"Provider '{selectedDatabaseProvider.Provider}' is not implemented. SQL is currently available.", Instance = context.Request.Path.Value });
                return;
            }

            await _next(context);
        }
    }
}
