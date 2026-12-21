using Azure;
using Azure.Identity;
using Azure.AI.DocumentIntelligence;
using DocumentScanner.API.Auth;
using DocumentScanner.Application.Authentication;
using DocumentScanner.Application.Applications;
using DocumentScanner.Application.Behaviors;
using DocumentScanner.Infrastructure;
using DocumentScanner.Infrastructure.Identity;
using DocumentScanner.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Chat;
using Scalar.AspNetCore;
using System.ClientModel.Primitives;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Submit).Assembly);
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssembly(typeof(Submit).Assembly);
builder.Services.AddControllers();

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwtOptions = builder.Configuration
    .GetSection(JwtOptions.SectionName)
    .Get<JwtOptions>() ?? new JwtOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "unique_name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .WithHeaders("Authorization", "Idempotency-Key", "Accept", "Content-Type")
              .WithMethods("POST", "OPTIONS");
    });
});


//Infrastructure DI
builder.Services.AddInfrastructure(builder.Configuration);


var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    var identitySeeder = scope.ServiceProvider.GetRequiredService<IdentityAdminSeeder>();
    await identitySeeder.SeedAsync();
}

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

    var docIntelligenceEndpoint = builder.Configuration["DocIntelligence:Endpoint"];
    DocumentIntelligenceClient? documentIntelligenceClient = null;

    if (Uri.TryCreate(docIntelligenceEndpoint, UriKind.Absolute, out var docIntelligenceUri))
    {
        documentIntelligenceClient = new DocumentIntelligenceClient(
            docIntelligenceUri,
            new DefaultAzureCredential());
    }

    app.MapPost("/api/document-intelligence", async (
        IFormFile? file,
        CancellationToken cancellationToken) =>
    {
        if (file is null || file.Length == 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["file"] = ["Dołącz plik do analizy."]
            });
        }

        if (documentIntelligenceClient is null)
        {
            return Results.Problem(
                "Ustaw DocIntelligence:Endpoint w lokalnej konfiguracji.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        await using var stream = file.OpenReadStream();
        var operation = await documentIntelligenceClient.AnalyzeDocumentAsync(
            WaitUntil.Completed,
            "prebuilt-read",
            BinaryData.FromStream(stream),
            cancellationToken: cancellationToken);

        return Results.Ok(new DocumentAnalysisResponse(operation.Value.Content));
    })
    .WithName("AnalyzeWithAzureDocumentIntelligence")
    .DisableAntiforgery();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public sealed record ChatRequest(string Message);

public sealed record ChatResponse(string Reply);

public sealed record DocumentAnalysisResponse(string Content);

