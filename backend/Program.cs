global using System.Xml.Linq;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<ArcaCatalog>();
builder.Services.AddSingleton<SifenCatalog>();
builder.Services.AddSingleton<SiiCatalog>();
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MemoryBufferThreshold = 5000000);
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ICountryAnalyzer, Argentina>();
builder.Services.AddSingleton<ICountryAnalyzer, Paraguay>();
builder.Services.AddSingleton<ICountryAnalyzer, Chile>();
builder.Services.AddSingleton<ICountryAnalyzer, Uruguay>();
builder.Services.AddSingleton<Analysis>();
var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
public partial class Program { }
