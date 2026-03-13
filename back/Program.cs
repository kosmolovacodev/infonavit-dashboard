using InegiDashboard.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Registro de Servicios (Inyección de Dependencias) ────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configuración de Swagger: Genera la documentación interactiva del API
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "INEGI Dashboard API",
        Version     = "v1",
        Description = "API REST que actúa como proxy para los indicadores de INEGI BIE 2.0 hacia el frontend."
    });
});

/**
 * Registro de HttpClient Tipado para IInegiService.
 * - Gestiona el ciclo de vida del socket automáticamente.
 * - Define un tiempo de espera (Timeout) de 30 segundos para evitar colgar el servidor.
 */
builder.Services.AddHttpClient<IInegiService, InegiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ─── Configuración de CORS ────────────────────────────────────────────────────
/**
 * CORS (Cross-Origin Resource Sharing):
 * Es vital para permitir que tu app de Quasar (que corre en un puerto) 
 * pueda hacer peticiones a este servidor .NET (que corre en otro).
 */
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:9000",
                "http://localhost:3000" 
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "INEGI Dashboard API v1");
        c.RoutePrefix = "swagger";
    });
}

// Aplicar la política de CORS antes de mapear los controladores
app.UseCors("AllowFrontend");

app.UseAuthorization();
app.MapControllers();

app.Run();