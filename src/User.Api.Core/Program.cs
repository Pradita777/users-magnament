using User.Api.Core.Contratos;
using User.Api.Core.Db;
using User.Api.Core.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Servicios de negocio sin estado: el contenedor los inyecta en UsersController.
// SaveUserBusiness no se registra porque recibe el User en su constructor:
// es un objeto por operación, no un servicio reutilizable.
// AddHttpClient y no AddScoped: le inyecta un HttpClient gestionado por
// IHttpClientFactory, que recicla las conexiones y evita el agotamiento de sockets.
builder.Services.AddHttpClient<CreateUserBusiness>();
builder.Services.AddScoped<GetUserBusiness>();
builder.Services.AddScoped<ValidateUserBusiness>();

var app = builder.Build();

// ---- Motor de persistencia ----
// Las dos implementaciones conviven en el código; aquí se elige cuál se usa,
// una sola vez y antes de atender la primera petición.
// Se cambia sin recompilar: appsettings.json, variable de entorno o argumento.
//   Storage__Provider=File   Storage__Path=/app/data/users
var provider = builder.Configuration["Storage:Provider"] ?? "Memory";

DataBase.UseProvider(
    provider.Equals("File", StringComparison.OrdinalIgnoreCase)
        ? new FileDatabase(builder.Configuration["Storage:Path"])
        : new MemoryDatabase());

app.Logger.LogInformation("Persistencia activa: {Provider}{Detalle}",
    DataBase.Instance.GetType().Name,
    DataBase.Instance is FileDatabase fileDb ? $" en {fileDb.StoragePath}" : string.Empty);

// Configure the HTTP request pipeline.

// Documento OpenAPI en /openapi/v1.json + Swagger UI encima, en /swagger.
// Se publican también fuera de Development para poder probar la API en la VM.
app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "User API v1");
    options.RoutePrefix = "swagger";
});

// En contenedor no hay certificado HTTPS: redirigir daría un 307 a un puerto
// que no escucha, y Swagger UI dejaría de funcionar.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
