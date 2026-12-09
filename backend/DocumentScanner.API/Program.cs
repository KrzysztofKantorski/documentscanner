using Azure.Identity;
using OpenAI;
using OpenAI.Chat;
using Scalar.AspNetCore;
using System.ClientModel.Primitives;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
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
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.Run();

public sealed record ChatRequest(string Message);

public sealed record ChatResponse(string Reply);

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
