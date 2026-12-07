using System;
using System.Text.Json.Serialization;
using IoC;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;
using Web.Controllers;

namespace Web
{
    public class Startup
    {
        private const string BadRequestType = "https://tools.ietf.org/html/rfc7231#section-6.5.1";
        private const string UnsupportedMediaType = "https://tools.ietf.org/html/rfc7231#section-6.5.13";
        private readonly IConfiguration configuration;

        public Startup(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public void ConfigureServices(IServiceCollection services, bool useDevelopmentDatabase)
        {
            DependencyContainer.RegisterServices(services, configuration, useDevelopmentDatabase);

            services.AddControllers(options => options.Filters.Add(new RequireRequestLengthFilter()))
                .AddJsonOptions(options => options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict)
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.ClientErrorMapping[StatusCodes.Status415UnsupportedMediaType].Link = UnsupportedMediaType;
                    var createDefaultResponse = options.InvalidModelStateResponseFactory;
                    options.InvalidModelStateResponseFactory = context =>
                    {
                        var result = createDefaultResponse(context);
                        if (result is ObjectResult { Value: ValidationProblemDetails problem })
                        {
                            problem.Type = BadRequestType;
                            PreserveUnframedDeleteError(context, problem);
                        }

                        return result;
                    };
                });

            services.AddSwaggerGen(options =>
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Entidade API", Version = "v1" }));
        }

        public void Configure(WebApplication app)
        {
            // WebApplication installs the developer exception page in Development.
            app.UseRouting();
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.RoutePrefix = "";
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Entidade API V1");
            });

            app.MapControllerRoute(name: "default", pattern: "{controller}/{action}/{id}");
        }

        private static bool HasNoHttp11BodyFraming(HttpRequest request)
        {
            return HttpProtocol.IsHttp11(request.Protocol) &&
                request.ContentLength == null &&
                !request.Headers.ContainsKey(HeaderNames.TransferEncoding);
        }

        private static void PreserveUnframedDeleteError(ActionContext context, ValidationProblemDetails problem)
        {
            var request = context.HttpContext.Request;
            if (context.ActionDescriptor is ControllerActionDescriptor action &&
                action.ControllerTypeInfo.AsType() == typeof(EntidadeController) &&
                action.MethodInfo.Name == nameof(EntidadeController.Delete) &&
                HasNoHttp11BodyFraming(request) &&
                MediaTypeHeaderValue.TryParse(request.ContentType, out var contentType) &&
                string.Equals(contentType.MediaType.Value, "application/json", StringComparison.OrdinalIgnoreCase) &&
                problem.Errors.Count == 1 && problem.Errors.ContainsKey(string.Empty))
            {
                // The original formatter attempted to read JSON on this unframed DELETE.
                problem.Errors.Remove(string.Empty);
                problem.Errors.Add("$", new[]
                {
                    "The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true. Path: $ | LineNumber: 0 | BytePositionInLine: 0."
                });
            }
        }

        private sealed class RequireRequestLengthFilter : IResourceFilter
        {
            public void OnResourceExecuting(ResourceExecutingContext context)
            {
                if (context.ActionDescriptor is ControllerActionDescriptor action &&
                    action.ControllerTypeInfo.AsType() == typeof(EntidadeController) &&
                    (action.MethodInfo.Name == nameof(EntidadeController.Post) ||
                     action.MethodInfo.Name == nameof(EntidadeController.Put)) &&
                    HasNoHttp11BodyFraming(context.HttpContext.Request))
                {
                    // Match the empty 411 previously returned before MVC processed the request.
                    context.HttpContext.Response.StatusCode = StatusCodes.Status411LengthRequired;
                    context.Result = new EmptyResult();
                }
            }

            public void OnResourceExecuted(ResourceExecutedContext context)
            {
            }
        }
    }
}
