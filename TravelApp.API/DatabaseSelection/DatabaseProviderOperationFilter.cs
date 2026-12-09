using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using TravelApp.BusinessLogic.DatabaseSelection;
using TravelApp.API.DatabaseSelection;

namespace TravelApp.API.DatabaseSelection
{
    /// <summary>Adds database provider selection to Swagger operations.</summary>
    public class DatabaseProviderOperationFilter : IOperationFilter
    {
        /// <summary>Adds a database provider header parameter to an OpenAPI operation.</summary>
        public void Apply(
            OpenApiOperation operation,
            OperationFilterContext context)
        {
            if (context.ApiDescription.ActionDescriptor
                .EndpointMetadata
                .OfType<UseSqlDatabaseAttribute>()
                .Any())
            {
                return;
            }

            operation.Parameters ??= [];

            operation.Parameters.Add(new OpenApiParameter
            {
                Name = HeaderName_For_DatabaseProvider.Key,
                In = ParameterLocation.Header,
                Description = "Database provider: Sql, Mongo or Graph.",
                Required = false,
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.String
                }
            });
        }
    }
}