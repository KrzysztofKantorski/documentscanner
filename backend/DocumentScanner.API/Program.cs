using Azure.Core;
using Azure.Identity;
using DocumentScanner.Application.Abstractions.AI;
using DocumentScanner.Application.Applications;
using DocumentScanner.Domain.Exceptions;
using DocumentScanner.Infrastructure;
using OpenAI;
using OpenAI.Chat;
using Scalar.AspNetCore;
using System.ClientModel.Primitives;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(Submit).Assembly));
builder.Services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
builder.Services.AddScoped<IApplicationRepository, ConsoleApplicationRepository>();
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .WithHeaders("Idempotency-Key", "Accept", "Content-Type")
              .WithMethods("POST", "OPTIONS");
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    var endpoint = builder.Configuration["OpenAI:Endpoint"];
    var deploymentName = builder.Configuration["OpenAI:DeploymentName"];
    ChatClient? chatClient = null;

    if (Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) &&
        !string.IsNullOrWhiteSpace(deploymentName))
    {
        var clientEndpoint = new Uri($"{endpointUri.ToString().TrimEnd('/')}/openai/v1/");
        var authenticationPolicy = new BearerTokenPolicy(
            new DefaultAzureCredential(),
            "https://ai.azure.com/.default");

#pragma warning disable OPENAI001
        chatClient = new ChatClient(
            deploymentName,
            authenticationPolicy,
            new OpenAIClientOptions { Endpoint = clientEndpoint });
#pragma warning restore OPENAI001
    }

    app.MapPost("/api/chat", async (
        ChatRequest request,
        CancellationToken cancellationToken) =>
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["message"] = ["Wiadomość nie może być pusta."]
            });
        }

        if (request.Message.Length > 4000)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["message"] = ["Wiadomość może mieć maksymalnie 4000 znaków."]
            });
        }

        if (chatClient is null)
        {
            return Results.Problem(
                "Ustaw OpenAI:Endpoint i OpenAI:DeploymentName w lokalnej konfiguracji.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var completion = await chatClient.CompleteChatAsync(
        [
            new SystemChatMessage("Odpowiadaj krótko i po polsku."),
            new UserChatMessage(request.Message)
        ],
        cancellationToken: cancellationToken);

        var reply = string.Join(
            Environment.NewLine,
            completion.Value.Content
                .Select(content => content.Text)
                .Where(text => !string.IsNullOrWhiteSpace(text)));

        if (string.IsNullOrWhiteSpace(reply))
        {
            return Results.Problem(
                "Azure OpenAI nie zwróciło tekstowej odpowiedzi.",
                statusCode: StatusCodes.Status502BadGateway);
        }

        return Results.Ok(new ChatResponse(reply));
    })
    .WithName("ChatWithAzureOpenAI");










    //Only for lcoal tests / presentation of MODULE 2
    //Does not require PDF, only cv content and job application is sent
    //Just to show OpenAI works with extraction service
    app.MapPost("/api/dev/evaluate-text", async (
    DevEvaluateTextRequest request,
    ICandidateScoringService scoringService,
    CancellationToken cancellationToken) =>
    {
        try
        {
            //Call CV evaluation service
            var result = await scoringService.EvaluateMatchAsync(
                request.ResumeText,
                request.JobDescription,
                cancellationToken
            );

            return Results.Ok(result);
        }

        catch (AiProcessingException ex)
        {
            var statusCode = ex.Reason switch
            {
                AiErrorReason.InvalidDocument or AiErrorReason.EmptyDocumentContent => StatusCodes.Status400BadRequest,
                AiErrorReason.RateLimitExceeded => StatusCodes.Status429TooManyRequests,
                AiErrorReason.InvalidModelResponse => StatusCodes.Status502BadGateway,
                _ => StatusCodes.Status503ServiceUnavailable
            };

            return Results.Problem(
                title: ex.Reason.ToString(),
                detail: ex.Message,
                statusCode: statusCode);
        }
    }).WithName("DevEvaluateResumeText");
}

app.UseCors("Frontend");
app.MapControllers();
app.Run();

public sealed record ChatRequest(string Message);
public sealed record DevEvaluateTextRequest(string ResumeText, string JobDescription);
public sealed record ChatResponse(string Reply);
