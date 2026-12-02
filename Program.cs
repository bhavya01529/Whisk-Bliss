using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Microsoft.AspNetCore.Identity;
using Whisk_Bliss.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Whisk_Bliss.Services;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<MyDbContext>(options =>
	 options.UseSqlServer(
		 builder.Configuration.GetConnectionString("MyDbContext")));

builder.Services.AddIdentityCore<Staff>(options =>
{
	options.User.RequireUniqueEmail = true;

	options.Password.RequiredLength = 10;
	options.Password.RequireUppercase = true;
	options.Password.RequireLowercase = true;
	options.Password.RequireNonAlphanumeric = true;

	options.Lockout.AllowedForNewUsers = true;
	options.Lockout.MaxFailedAccessAttempts = 5;
	options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<MyDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

//var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing.");

//var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer is missing.");

//var jwtAudience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience is missing.");







builder.Services
	.AddAuthentication(IdentityConstants.ApplicationScheme)
	.AddIdentityCookies();

// Customer OTP sign-in uses its own cookie, separate from Staff Identity.
builder.Services.AddAuthentication()
	.AddCookie(CustomerCookieDefaults.Scheme, options =>
	{
		options.Cookie.Name = "__Host-WhiskBlissCustomer";
		options.Cookie.HttpOnly = true;
		options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
		options.Cookie.SameSite = SameSiteMode.Lax;
		options.Cookie.Path = "/";
		options.ExpireTimeSpan = TimeSpan.FromDays(7);
		options.SlidingExpiration = true;

		// APIs return status codes instead of redirecting to a login webpage.
		options.Events.OnRedirectToLogin = context =>
		{
			context.Response.StatusCode = StatusCodes.Status401Unauthorized;
			return Task.CompletedTask;
		};
		options.Events.OnRedirectToAccessDenied = context =>
		{
			context.Response.StatusCode = StatusCodes.Status403Forbidden;
			return Task.CompletedTask;
		};
	});

builder.Services.AddScoped<IEmailOtpSender, SmtpEmailOtpSender>();

// Limit public OTP requests and verification attempts by client IP.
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
});

builder.Services.AddAuthorization();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
	var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

	string[] roles = ["Admin", "Staff"];

	foreach (var role in roles)
	{
		if (!await roleManager.RoleExistsAsync(role))
		{
			var result = await roleManager.CreateAsync(new IdentityRole(role));

			if (!await roleManager.RoleExistsAsync(role))
			{
				throw new InvalidOperationException(
					$"Could not create role '{role} : " + string.Join(", ", result.Errors.Select(error => error.Description)));
				
			}
		}
	}
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();

	app.UseSwaggerUI(options =>
	{
		options.SwaggerEndpoint(
			"/openapi/v1.json",
			"Whisk & Bliss API");
	});
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
