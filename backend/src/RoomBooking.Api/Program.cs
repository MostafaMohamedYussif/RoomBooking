using System.Diagnostics;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.OpenApi.Models;
using RoomBooking.Api.ErrorHandling;
using RoomBooking.Application;
using RoomBooking.Application.Bookings;
using RoomBooking.Infrastructure;

const string FrontendCorsPolicy = "Frontend";

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("RoomBooking")
    ?? throw new InvalidOperationException("Connection string 'RoomBooking' is missing.");

builder.Services
    .AddApplication()
    .AddInfrastructure(connectionString);

builder.Services
    .AddControllers(options =>
    {
        // Without this, a body that fails to parse also reports "The request field is required."
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        // Report errors under the JSON names the client sent ("startTime"), not the C# names ("StartTime").
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());

        // Unparseable query/route values (e.g. ?date=abc) are completed with the field's format in ValidationProblemResponse.
        options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, _) =>
            $"'{value}' {ValidationProblemResponse.UnreadableValueSuffix}");
        options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(value =>
            $"'{value}' {ValidationProblemResponse.UnreadableValueSuffix}");
    })
    .AddJsonOptions(options =>
        // Don't leak .NET type names and byte positions in "invalid JSON" errors.
        options.AllowInputFormatterExceptionMessages = false)
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = ValidationProblemResponse.Create);
builder.Services.AddProblemDetails(options =>
    // Every error carries the same traceId as the request logs, like the built-in validation errors do.
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? context.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// GET /health: used by the Docker healthcheck so the frontend container starts once the API is up.
builder.Services.AddHealthChecks();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Room Booking API",
        Version = "v1",
        Description = "Book meeting rooms without double bookings."
    });

    // Show the /// comments from the Api and Application projects in Swagger.
    foreach (var xmlFile in new[] { Assembly.GetExecutingAssembly(), typeof(CreateBookingRequest).Assembly }
                 .Select(a => Path.Combine(AppContext.BaseDirectory, $"{a.GetName().Name}.xml"))
                 .Where(File.Exists))
    {
        options.IncludeXmlComments(xmlFile);
    }
});

var app = builder.Build();

await app.Services.InitialiseDatabaseAsync();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors(FrontendCorsPolicy);

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.Run();
