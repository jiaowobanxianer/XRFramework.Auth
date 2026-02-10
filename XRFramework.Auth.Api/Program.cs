using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json.Serialization;
using XRFramework.Auth.Api; // 确保 AppDbContext 在此命名空间

var builder = WebApplication.CreateBuilder(args);

// --- 1. 基础服务与 JSON 配置 ---
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // 将枚举转为字符串（如：Permissions.ViewTwin 传给前端是 "ViewTwin" 而不是 1）
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // 确保属性名匹配不区分大小写
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// --- 2. 数据库配置 ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=xr_auth.db"));

// --- 3. JWT 核心配置 ---
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? "XR_Framework_Secure_Key_2026_Must_Be_Long_Enough_32Chars!";
var jwtIssuer = jwtSection["Issuer"] ?? "XRFramework";

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// --- 4. 动态 CORS 配置 ---
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
                     ?? new[] { "https://localhost:5001", "http://localhost:5000" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials(); // 如果未来涉及 Cookie 必须开启
    });
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try 
    {
        // 自动执行 Migrations 文件夹下的所有脚本
        context.Database.Migrate(); 
        Console.WriteLine("---- 数据库同步成功 (包含种子用户) ----");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"---- 数据库同步失败: {ex.Message} ----");
    }
}
// --- 5. 中间件管道 (顺序非常重要) ---
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


// 必须在 Authentication 之前启用 CORS
app.UseCors("BlazorPolicy");

app.UseAuthentication(); // 识别 Token
app.UseAuthorization(); // 校验权限

app.MapControllers();

app.Run();