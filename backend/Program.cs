using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ConsultasPlan.Configuration;
using ConsultasPlan.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=consultas.db;Foreign Keys=True"));

builder.Services.AddOptions<TurnosOptions>()
    .Bind(builder.Configuration.GetSection(TurnosOptions.Seccion))
    .Validate(options => options.DuracionTurno > 0,
        "La duración del turno debe ser mayor a cero.")
    .ValidateOnStart();

builder.Services.AddOptions<PoliticaCuposOptions>()
    .Bind(builder.Configuration.GetSection(PoliticaCuposOptions.Seccion))
    .Validate(options => options.LimiteAnual > 0,
        "El límite anual de cupos debe ser mayor a cero.")
    .Validate(options => options.LimiteMensual > 0,
        "El límite mensual de cupos debe ser mayor a cero.")
    .ValidateOnStart();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.ReferenceHandler =
        System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    options.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var politicaCuposOptions = services.GetRequiredService<IOptions<PoliticaCuposOptions>>().Value;
    var db = services.GetRequiredService<AppDbContext>();
    var logger = app.Services.GetRequiredService<ILogger<Program>>();

    db.Database.EnsureCreated();
    DbSeeder.Seed(db);

    if (politicaCuposOptions.RecalcularAlInicio)
    {
        try
        {
            CuposReconciliador.Reconciliar(db, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error durante la reconciliación de cupos de nutrición presencial.");
            throw;
        }
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();
app.MapControllers();
app.Run();
