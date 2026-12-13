using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PrevisaoFaturamento.Api.Infra;
using PrevisaoFaturamento.Api.Licenciamento;
using PrevisaoFaturamento.Application.Escalas;
using PrevisaoFaturamento.Application.Faturamentos;
using PrevisaoFaturamento.Application.Identidade;
using PrevisaoFaturamento.Application.Unidades;
using PrevisaoFaturamento.Domain.Escalas;
using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Identidade;
using PrevisaoFaturamento.Domain.Unidades;
using PrevisaoFaturamento.Infrastructure.Escalas;
using PrevisaoFaturamento.Infrastructure.Faturamentos;
using PrevisaoFaturamento.Infrastructure.Identidade;
using PrevisaoFaturamento.Infrastructure.Persistence;
using PrevisaoFaturamento.Infrastructure.Unidades;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

// 1. ProblemDetails (RFC 7807) nativo
builder.Services.AddProblemDetails();
// 1. ProblemDetails (RFC 7807), tratamento global de erros, backup e rate limiting
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<BackupService>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth-strict", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 10;
        opt.QueueLimit = 0;
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// 2. Swagger com suporte a Bearer Token para facilitar testes
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Previsão de Faturamento API", Version = "v1" });
    c.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Insira apenas o token JWT gerado no login/registro.",
        }
    );
    c.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        }
    );
});

// 3. Banco de Dados SQLite multiplataforma (Fedora: ~/.local/share/PrevisaoFaturamento | Windows: %LocalAppData%\PrevisaoFaturamento)
var pastaDados = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "PrevisaoFaturamento"
);
Directory.CreateDirectory(pastaDados);

var dbPath =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? $"Data Source={AppPaths.DatabaseFile}";

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(dbPath));

// 4. Injeção de Dependência - Módulo Identidade
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddSingleton<ISenhaHasher, SenhaHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddScoped<RegistrarUsuarioUseCase>();
builder.Services.AddScoped<AutenticarUseCase>();
builder.Services.AddScoped<ObterUsuarioLogadoUseCase>();

// Módulo Unidades
builder.Services.AddScoped<IUnidadeRepository, UnidadeRepository>();
builder.Services.AddScoped<CriarUnidadeUseCase>();
builder.Services.AddScoped<ListarUnidadesUseCase>();
builder.Services.AddScoped<DesativarUnidadeUseCase>();
builder.Services.AddScoped<IFaturamentoDiarioRepository, FaturamentoDiarioRepository>();
builder.Services.AddScoped<FaturamentoUseCases>();
builder.Services.AddScoped<ObterDetalhesUnidadeUseCase>();
builder.Services.AddSingleton<MotorPrevisaoService>();

// Escalas
builder.Services.AddScoped<IFuncionarioRepository, FuncionarioRepository>();
builder.Services.AddScoped<EscalaUseCases>();

// Licenciamento
builder.Services.AddSingleton<LicencaService>();
builder.WebHost.UseUrls("http://127.0.0.1:5005");
builder.Logging.AddProvider(new FileLoggerProvider(AppPaths.LogsDir));


// 5. Autenticação JWT Bearer
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || builder.Environment.IsProduction())
{
    jwtKey = AppPaths.ObterOuGerarChaveJwt();
    builder.Configuration["Jwt:Key"] = jwtKey;
}


builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "PrevisaoFaturamento.Api",
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "PrevisaoFaturamento.Web",
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Cria o banco SQLite, aplica migrations e ativa o modo WAL
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");

    var backupService = scope.ServiceProvider.GetRequiredService<BackupService>();
    backupService.ExecutarBackupDiarioSeNecessario();
}



app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRateLimiter();
app.UseMiddleware<LicencaMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


// Endpoint de saúde (Fase 0.4)
app.MapGet(
    "/api/saude",
    () =>
        Results.Ok(
            new
            {
                Status = "Online",
                Ambiente = app.Environment.EnvironmentName,
                Timestamp = DateTime.UtcNow,
            }
        )
);

app.Run();

//Necessário para os testes de integração com WebApplicationFactory
public partial class Program { }
