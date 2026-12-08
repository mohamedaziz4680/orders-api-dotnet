using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Orders.Application;
using Orders.Application.Orders;
using Orders.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Default") ?? "Data Source=orders.db");

// Demo-only signing key. In a real service this comes from a secret store.
var jwtKey = builder.Configuration["Jwt:Key"] ?? "demo-signing-key-change-me-please-32-chars";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "orders-api-demo";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Orders API - portfolio demo",
        Version = "v1",
        Description = "ASP.NET Core 8, Clean Architecture, CQRS. Synthetic data only."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Call POST /auth/token first, then paste the token here."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

await app.Services.SeedAsync();

app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok", at = DateTimeOffset.UtcNow }));

app.MapPost("/auth/token", (LoginRequest request, IConfiguration config) =>
{
    // Demo credentials only: the user name is echoed, the password is ignored.
    if (string.IsNullOrWhiteSpace(request.Username))
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["username"] = new[] { "Username is required." }
        });

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        claims: new[] { new Claim(ClaimTypes.Name, request.Username), new Claim(ClaimTypes.Role, "demo") },
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: credentials);

    return Results.Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), token_type = "Bearer" });
}).AllowAnonymous();

var orders = app.MapGroup("/api/orders").RequireAuthorization();

orders.MapPost("/", async (
    CreateOrderCommand command,
    IValidator<CreateOrderCommand> validator,
    IMediator mediator,
    CancellationToken ct) =>
{
    var result = await validator.ValidateAsync(command, ct);
    if (!result.IsValid)
        return Results.ValidationProblem(result.ToDictionary());

    var id = await mediator.Send(command, ct);
    return Results.Created($"/api/orders/{id}", new { id });
});

orders.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
{
    var order = await mediator.Send(new GetOrderQuery(id), ct);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

orders.MapGet("/", async (int page, int pageSize, IMediator mediator, CancellationToken ct) =>
{
    var ordersPage = await mediator.Send(new ListOrdersQuery(page, pageSize), ct);
    return Results.Ok(ordersPage);
});

app.Run();

public sealed record LoginRequest(string Username, string Password);

public partial class Program { }
