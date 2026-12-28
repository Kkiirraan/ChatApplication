using ChatApplication.MessageService.Application.Interfaces;
using ChatApplication.MessageService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// DataBase connection
builder.Services.AddDbContext<MessageDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MessageDbConnection")));

builder.Services.AddScoped<IMessageDbContext>(serviceProvider =>
    serviceProvider.GetRequiredService<MessageDbContext>());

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
