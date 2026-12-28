using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Whisk_Bliss.Data;
using Whisk_Bliss.Models;
using Whisk_Bliss.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200",
                "http://localhost:4201",
                "http://localhost:61684",
                "http://localhost:50928",
                "http://localhost:56932",
                "http://localhost:4300")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddOpenApi(options =>
{
    // Add the Bearer scheme to OpenAPI so Swagger UI displays its Authorize button.
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste the access token returned by customer or staff login."
        };
        return Task.CompletedTask;
    });

    // Mark only protected operations as requiring the Bearer token.
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var allowsAnonymous = metadata.OfType<AllowAnonymousAttribute>().Any();
        var requiresAuthorization = metadata.OfType<IAuthorizeData>().Any();

        if (!allowsAnonymous && requiresAuthorization)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MyDbContext")));

// Use ASP.NET's password hasher without Identity's user table/schema.
builder.Services.AddScoped<IPasswordHasher<Staff>, PasswordHasher<Staff>>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

// Use separate JWT schemes so staff tokens cannot authorize customer APIs.
builder.Services
    .AddAuthentication()
    .AddJwtBearer(JwtSchemes.Customer, options =>
        ConfigureJwt(options, "Jwt:Customer", "customer"))
    .AddJwtBearer(JwtSchemes.Staff, options =>
        ConfigureJwt(options, "Jwt:Staff", "staff"));

builder.Services.AddScoped<IEmailOtpSender, SmtpEmailOtpSender>();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("CustomerOtpRequest", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("CustomerOtpVerify", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("StaffPasswordResetRequest", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("StaffPasswordResetConfirm", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AccessPolicies.ManagementDashboardView,
        policy => policy.RequireClaim("permission", AccessPermissions.ManagementDashboardView));
    options.AddPolicy(AccessPolicies.StaffRead,
        policy => policy.RequireClaim("permission", AccessPermissions.StaffRead));
    options.AddPolicy(AccessPolicies.StaffCreateEmployee,
        policy => policy.RequireClaim("permission", AccessPermissions.StaffCreateEmployee));
    options.AddPolicy(AccessPolicies.StaffUpdate,
        policy => policy.RequireClaim("permission", AccessPermissions.StaffUpdate));
    options.AddPolicy(AccessPolicies.StaffDeactivate,
        policy => policy.RequireClaim("permission", AccessPermissions.StaffDeactivate));
    options.AddPolicy(AccessPolicies.RolesRead,
        policy => policy.RequireClaim("permission", AccessPermissions.RolesRead));
    options.AddPolicy(AccessPolicies.EmployeeRoleAssign, policy => policy.RequireAssertion(context =>
        context.User.HasClaim("permission", AccessPermissions.EmployeeRoleAssign) ||
        context.User.HasClaim("permission", AccessPermissions.ManagementRoleAssign)));
    options.AddPolicy(AccessPolicies.OrdersRead,
        policy => policy.RequireClaim("permission", AccessPermissions.OrdersRead));
    options.AddPolicy(AccessPolicies.OrdersUpdate,
        policy => policy.RequireClaim("permission", AccessPermissions.OrdersUpdate));
    options.AddPolicy(AccessPolicies.MenuRead,
        policy => policy.RequireClaim("permission", AccessPermissions.MenuRead));
    options.AddPolicy(AccessPolicies.MenuManage,
        policy => policy.RequireClaim("permission", AccessPermissions.MenuManage));
    options.AddPolicy(AccessPolicies.CategoriesRead,
        policy => policy.RequireClaim("permission", AccessPermissions.CategoriesRead));
    options.AddPolicy(AccessPolicies.CategoriesManage,
        policy => policy.RequireClaim("permission", AccessPermissions.CategoriesManage));
    options.AddPolicy(AccessPolicies.ProductionRead,
        policy => policy.RequireClaim("permission", AccessPermissions.ProductionRead));
    options.AddPolicy(AccessPolicies.ProductionManage,
        policy => policy.RequireClaim("permission", AccessPermissions.ProductionManage));
    options.AddPolicy(AccessPolicies.InventoryRead,
        policy => policy.RequireClaim("permission", AccessPermissions.InventoryRead));
    options.AddPolicy(AccessPolicies.InventoryManage,
        policy => policy.RequireClaim("permission", AccessPermissions.InventoryManage));
    options.AddPolicy(AccessPolicies.DeliveryRead,
        policy => policy.RequireClaim("permission", AccessPermissions.DeliveryRead));
    options.AddPolicy(AccessPolicies.DeliveryManage,
        policy => policy.RequireClaim("permission", AccessPermissions.DeliveryManage));
    options.AddPolicy(AccessPolicies.ReportsRead,
        policy => policy.RequireClaim("permission", AccessPermissions.ReportsRead));
});

var app = builder.Build();

await InitialCeoBootstrapper.CreateIfConfiguredAsync(app.Services, builder.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Whisk & Bliss API");
    });
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("AngularFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

void ConfigureJwt(
    JwtBearerOptions options,
    string sectionName,
    string expectedTokenType)
{
    var settings = builder.Configuration.GetSection(sectionName);
    var encodedKey = settings["Key"]
        ?? throw new InvalidOperationException(
            $"Missing configuration value: {sectionName}:Key");

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Convert.FromBase64String(encodedKey)),
        ValidateIssuer = true,
        ValidIssuer = settings["Issuer"],
        ValidateAudience = true,
        ValidAudience = settings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = ClaimTypes.Name
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var tokenType = context.Principal?.FindFirst("token_type")?.Value;
            if (tokenType != expectedTokenType)
            {
                context.Fail("This token is for a different account type.");
                return;
            }

            var tokenId = context.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            if (string.IsNullOrWhiteSpace(tokenId))
            {
                context.Fail("The token is missing its identifier.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<MyDbContext>();
            var isRevoked = await db.RevokedTokens
                .AnyAsync(item => item.TokenId == tokenId, context.HttpContext.RequestAborted);
            if (isRevoked)
            {
                context.Fail("This token has been revoked.");
                return;
            }

            if (expectedTokenType == "staff")
            {
                var staffIdValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var versionValue = context.Principal?.FindFirstValue("authz_version");
                if (!int.TryParse(staffIdValue, out var staffId) ||
                    !int.TryParse(versionValue, out var authorizationVersion))
                {
                    context.Fail("The staff token is missing authorization state.");
                    return;
                }

                var staffState = await db.Staff
                    .AsNoTracking()
                    .Where(staff => staff.Id == staffId)
                    .Select(staff => new { staff.IsActive, staff.AuthorizationVersion })
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

                if (staffState is null || !staffState.IsActive ||
                    staffState.AuthorizationVersion != authorizationVersion)
                {
                    context.Fail("This staff session is no longer active.");
                    return;
                }
            }

        }
    };
}


