using Azure;
using Azure.AI.DocumentIntelligence;
using Azure.Core;
using Azure.Identity;
using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Application.Authentication;
using DocumentScanner.Application.Applications;
using DocumentScanner.Infrastructure.AI;
using DocumentScanner.Infrastructure.Identity;
using DocumentScanner.Infrastructure.Options;
using DocumentScanner.Infrastructure.Persistence;
using DocumentScanner.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;
using Polly;
using Polly.Retry;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace DocumentScanner.Infrastructure
{
    public static class DependencyInjection
    {
        public const string AiResiliencePipelineKey = "azure-ai-pipeline";

        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration
            )
        {

            //Check if config fields are provided
            services.AddOptions<DocumentIntelligenceOptions>()
                 .Bind(configuration.GetSection(DocumentIntelligenceOptions.SectionName))
                 .ValidateDataAnnotations()
                 .ValidateOnStart();

            services.AddOptions<OpenAIOptions>()
                .Bind(configuration.GetSection(OpenAIOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();



            //Entra ID identity
            //local: Azure CLI,
            //prod: Managed Identity
            services.AddSingleton<TokenCredential>(_ => new DefaultAzureCredential());


            //Document Intelligence client
            services.AddSingleton(sp =>
            {
                var options = sp.GetRequiredService<IOptions<DocumentIntelligenceOptions>>().Value;
                var credential = sp.GetRequiredService<TokenCredential>();


                var clientOptions = new DocumentIntelligenceClientOptions
                {
                    Retry = { MaxRetries = 0 }
                };

                return new DocumentIntelligenceClient(new Uri(options.Endpoint), credential);
            });



            //OpenAI client
            services.AddSingleton(sp =>
            {
                var options = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
                var credential = sp.GetRequiredService<TokenCredential>();

                var clientEndpoint = new Uri($"{options.Endpoint.TrimEnd('/')}/openai/v1/");

                var authenticationPolicy = new BearerTokenPolicy(
                    credential,
                    "https://ai.azure.com/.default"
                );

                var clientOptions = new OpenAIClientOptions
                {
                    Endpoint = clientEndpoint,
                    RetryPolicy = new ClientRetryPolicy(maxRetries: 0)
                };

#pragma warning disable OPENAI001
                return new ChatClient(
                    options.DeploymentName,
                    authenticationPolicy,
                    new OpenAIClientOptions { Endpoint = clientEndpoint });
#pragma warning restore OPENAI001

            });



            //Polly (request retrying policy)
            services.AddResiliencePipeline(AiResiliencePipelineKey, (builder, context) =>
            {
                var logger = context.ServiceProvider
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("AiResiliencePipeline");

                builder.AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = 3,

                    //The back-off algorithm type to generate the delay(s) between retry attempts.
                    //Exponential will generate: 2, 4, 8... 
                    BackoffType = DelayBackoffType.Exponential,

                    //Delay between retry attempts
                    Delay = TimeSpan.FromSeconds(2),

                    //Add random offset to delay
                    UseJitter = true,


                    //Decide wich exceptinos are considered
                    //Only temporary errors like 429
                    ShouldHandle = new PredicateBuilder()
                        .Handle<RequestFailedException>(ex => IsTransientStatusCode(ex.Status))
                        .Handle<ClientResultException>(ex => IsTransientStatusCode(ex.Status))
                        .Handle<HttpRequestException>(),


                    OnRetry = args =>
                    {
                        logger.LogWarning(
                            args.Outcome.Exception,
                            "Transient Azure AI error encountered. Retry attempt {AttemptNumber} after {RetryDelay}ms.",
                            args.AttemptNumber + 1,
                            args.RetryDelay.TotalMilliseconds
                        );

                        return ValueTask.CompletedTask;
                    }
                });
            });



            //Services
            services.AddScoped<IDocumentTextExtractor, AzureDocumentTextExtractor>();
            services.AddScoped<ICandidateScoringService, OpenAiMatchingService>();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' is not configured.");
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));
            services.AddIdentityCore<AppUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.SignIn.RequireConfirmedEmail = true;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            services.AddScoped<ILoginService, IdentityLoginService>();
            services.AddScoped<IdentityAdminSeeder>();
            services.AddScoped<IApplicationRepository, PostgresApplicationRepository>();
            services.AddSingleton<ICvFileStorage, LocalCvFileStorage>();

            return services;
        }


        
   




        private static bool IsTransientStatusCode(int statusCode)
        {
            // 408 Request Timeout, 429 Too Many Requests, 500/502/503/504 
            return statusCode is 408 or 429 or 500 or 502 or 503 or 504;
        }
    }
}
