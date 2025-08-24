using SmartCitySurveillance.Extensions;
using SmartCitySurveillance.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.ConfigureApplicationLogging();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();

builder.Services.ConfigureApplicationServices(builder.Configuration);
builder.Services.ConfigureApplicationAuthentication(builder.Configuration);
builder.Services.ConfigureApplicationSwagger();

builder.Services.AddCors(options =>
{
    options.AddPolicy("SCC_Client", p =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        p.WithOrigins(origins)
         .AllowAnyMethod()
         .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors("SCC_Client");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<GlobalExceptionMiddleware>();

app.MapControllers();

app.RegisterApplicationEndpoints();

app.Run();
