using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Data;
using Microsoft.AspNetCore.Identity;
using Whisk_Bliss.Models;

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

	options.Password.RequiredLength = 10
})


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
