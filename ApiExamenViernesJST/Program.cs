using Microsoft.Extensions.FileProviders;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200") // El puerto exacto de tu Angular
              .AllowAnyHeader()                     // Permite cualquier cabecera
              .AllowAnyMethod();                    // Permite GET, POST, PUT, DELETE...
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{

}

app.MapOpenApi();
app.MapScalarApiReference();
app.MapGet("/", context =>
{
    context.Response.Redirect("/scalar");
    return Task.CompletedTask;
});

app.UseHttpsRedirection();

var rutaWwwroot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

if (!Directory.Exists(rutaWwwroot))
{
    Directory.CreateDirectory(rutaWwwroot);
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(rutaWwwroot),
    RequestPath = ""
});

app.UseCors("PermitirAngular");

app.UseAuthorization();
app.MapControllers();

app.Run();

