global using System.Xml.Linq;
ToolkitHost.Create(args).Run();
public partial class Program { }

public static class ToolkitHost
{
    public static WebApplication Create(string[] args, DesktopSession? desktop = null)
    {
        var builder = desktop == null ? WebApplication.CreateBuilder(args) :
            WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ApplicationName = typeof(ToolkitHost).Assembly.GetName().Name,
                ContentRootPath = AppContext.BaseDirectory,
                Args = ["--urls", "http://127.0.0.1:0"]
            });
        LocalSecurity.Configure(builder);
        builder.Services.AddControllers();
        builder.Services.AddSingleton<ArcaCatalog>();
        builder.Services.AddSingleton<SifenCatalog>();
        builder.Services.AddSingleton<SiiCatalog>();
        builder.Services.AddSingleton<DgiCatalog>();
        builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MemoryBufferThreshold = 5000000);
        builder.Services.AddSwaggerGen(o => o.MapType<SignatureState>(() => new Microsoft.OpenApi.Models.OpenApiSchema { Type = "string", Enum = Enum.GetNames<SignatureState>().Select(name => (Microsoft.OpenApi.Any.IOpenApiAny)new Microsoft.OpenApi.Any.OpenApiString(name)).ToList() }));
        builder.Services.AddSingleton<ICountryAnalyzer, Argentina>();
        builder.Services.AddSingleton<ICountryAnalyzer, Paraguay>();
        builder.Services.AddSingleton<ICountryAnalyzer, Chile>();
        builder.Services.AddSingleton<ICountryAnalyzer, Uruguay>();
        builder.Services.AddSingleton<Analysis>();
        var app = builder.Build();
        app.UseMiddleware<LocalSecurity>();
        app.UseRateLimiter();
        if (desktop == null)
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        else
        {
            app.Use(desktop.Handle);
            app.UseDefaultFiles();
            app.UseStaticFiles();
        }
        app.MapControllers();
        return app;
    }
}
