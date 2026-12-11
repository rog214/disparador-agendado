using DisparadorAgendado.Api.Data;
using DisparadorAgendado.Api.Endpoints;
using DisparadorAgendado.Api.Repositories;
using DisparadorAgendado.Api.Services;
using DisparadorAgendado.Api.Workers;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var stringConexao = builder.Configuration.GetConnectionString("ConexaoPadrao")
    ?? "Data Source=App_Data/disparador.db";

DatabaseInitializer.GarantirDiretorioSqlite(stringConexao, builder.Environment.ContentRootPath);

builder.Services.AddDbContext<AppDbContext>(opcoes =>
    opcoes.UseSqlite(stringConexao));

var tempoLimiteSegundos = ConfiguracaoDisparo.ResolverTempoLimiteSegundos(builder.Configuration);

builder.Services.AddHttpClient(DisparoService.NomeClienteHttp, cliente =>
{
    cliente.Timeout = TimeSpan.FromSeconds(tempoLimiteSegundos);
    cliente.DefaultRequestHeaders.UserAgent.ParseAdd("DisparadorAgendado/1.0");
});

builder.Services.AddSingleton<CoordenadorDisparo>();
builder.Services.AddScoped<ISiteRepository, SiteRepository>();
builder.Services.AddScoped<IConfiguracaoRepository, ConfiguracaoRepository>();
builder.Services.AddScoped<IDisparoService, DisparoService>();
builder.Services.AddHostedService<DisparoAutomaticoWorker>();

var origensPermitidas = builder.Configuration
    .GetSection("OrigensPermitidas")
    .Get<string[]>() ?? ["http://localhost:4200", "http://127.0.0.1:4173"];

builder.Services.AddCors(opcoes =>
{
    opcoes.AddPolicy("PoliticaFrontend", politica =>
    {
        if (origensPermitidas.Contains("*"))
        {
            politica.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            politica.WithOrigins(origensPermitidas).AllowAnyHeader().AllowAnyMethod();
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("PoliticaFrontend");

using (var escopo = app.Services.CreateScope())
{
    var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    DatabaseInitializer.Inicializar(contexto);
}

app.MapearSitesEndpoints();
app.MapearDisparosEndpoints();

var indexWwwroot = Path.Combine(
    app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
    "index.html");

if (File.Exists(indexWwwroot))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.MapFallbackToFile("index.html");
}

app.Run();

public partial class Program;
