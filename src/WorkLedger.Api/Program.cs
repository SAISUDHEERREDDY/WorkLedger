using Microsoft.EntityFrameworkCore;
using WorkLedger.Api.Data;
using WorkLedger.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<WorkLedgerDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDevelopment", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("AngularDevelopment");

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "WorkLedger.Api",
    timestampUtc = DateTime.UtcNow
})).WithTags("Health");

app.MapClientEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorkLedgerDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.Run();

public partial class Program;
