using CredoBackend.BackgroundJobs;
using CredoBackend.Models;
using CredoBackend.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IObservationService, ObservationService>();
builder.Services.AddHttpClient<IMigrateDataJob, MigrateDataJob>(client =>
{
    client.BaseAddress = new Uri("http://hapi.fhir.org/baseR4/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});


builder.Services.AddDbContext<CredoDbContext>(options =>
    options.UseSqlite("Data Source=credotakehome.db"));


builder.Services.AddCors(options =>  
{  
    options.AddDefaultPolicy(
        policy =>
        {
            policy.AllowAnyOrigin()
                .SetIsOriginAllowedToAllowWildcardSubdomains()
                .AllowAnyHeader()
                .AllowAnyMethod();
        });
}); 

var app = builder.Build();

app.UseCors();

app.MapControllers();

app.Run();
