using OrderGenerator.Core.Services;
using OrderGenerator.Core.Services.Interfaces;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

//builder.Services.AddCors(options =>
//{
//    options.AddPolicy("ViteFrontend", policy =>
//    {
//        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
//              .AllowAnyHeader()
//              .AllowAnyMethod();
//    });
//});


CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<FixInitiatorService>();
builder.Services.AddSingleton<IFixInitiatorService>(sp => sp.GetRequiredService<FixInitiatorService>());
builder.Services.AddHostedService<InitiatorHostedService>();

//builder.WebHost.UseUrls("http://localhost:5100");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
