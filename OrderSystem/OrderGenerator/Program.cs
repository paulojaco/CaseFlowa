using OrderGenerator.Core.Services;
using OrderGenerator.Core.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<FixInitiatorService>();
builder.Services.AddSingleton<IFixInitiatorService>(sp => sp.GetRequiredService<FixInitiatorService>());
builder.Services.AddHostedService<InitiatorHostedService>();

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
