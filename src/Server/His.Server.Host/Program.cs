using System.Text;
using His.Server.Core.BuildingBlocks;
using His.Server.Core.Services;
using His.Server.Host.Hubs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SqlSugar;

var builder = WebApplication.CreateBuilder(args);

var dbConn = builder.Configuration["Database:ConnectionString"]
             ?? throw new InvalidOperationException("缺少 Database:ConnectionString 配置");
var dbTypeName = builder.Configuration["Database:DbType"] ?? "PostgreSQL";
var dbType = dbTypeName.ToLowerInvariant() switch
{
    "dm" or "dameng" => DbType.Dm,
    "kdbndp" or "kingbase" => DbType.Kdbndp,
    _ => DbType.PostgreSQL
};

builder.Services.AddSingleton<ISqlSugarClient>(_ => new SqlSugarScope(new ConnectionConfig
{
    ConnectionString = dbConn,
    DbType = dbType,
    IsAutoCloseConnection = true
}));

builder.Services.AddSingleton(new SnowflakeIdGenerator(workerId: 1));
builder.Services.AddScoped<PermissionService>();
builder.Services.AddScoped<SecurityAuditService>();
builder.Services.AddScoped<ISignatureService, PkiSignatureService>();
builder.Services.AddScoped<RxReviewService>();

var jwtKey = builder.Configuration["Jwt:SecretKey"] ?? "DEV_ONLY_FALLBACK_KEY_REPLACE_IN_PRODUCTION_2026";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "His.Server",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "His.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v2", new OpenApiInfo { Title = "澄心 HIS v2.1 API（.NET 10 / 一院多区）", Version = "v2.1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "请输入 Bearer {token}",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v2/swagger.json", "澄心 HIS v2.1 API"));

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (ISqlSugarClient db) =>
{
    var now = await db.Ado.GetDateTimeAsync("SELECT CURRENT_TIMESTAMP");
    var schemaCount = await db.Ado.GetIntAsync(
        "SELECT count(*) FROM information_schema.schemata WHERE schema_name IN ('identity','masterdata','orders','pki','audit','lis','ris','emr')");
    return Results.Ok(new
    {
        status = "healthy",
        version = "2.1.0",
        runtime = Environment.Version.ToString(),
        dbType = dbType.ToString(),
        v21CoreSchemasReady = schemaCount,
        dbTime = now
    });
});

app.MapControllers();
app.MapHub<HisNotificationHub>("/hubs/his");

app.Run();
