using RoomBooking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("RoomBooking")
    ?? throw new InvalidOperationException("Connection string 'RoomBooking' is missing.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await app.Services.InitialiseDatabaseAsync();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();
