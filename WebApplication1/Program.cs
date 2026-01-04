using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using WebApplication1.Models;
using WebApplication1.Data; // Importar o Seeder
using WebApplication1.Services;
using Microsoft.AspNetCore.DataProtection;
using System.Net;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
        sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddScoped<ILoggingService, LoggingService>();

var dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "DataProtection-Keys");
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("Chassos")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

if (OperatingSystem.IsWindows())
{
    dataProtectionBuilder.ProtectKeysWithDpapi();
}

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ApenasVendedores", policy =>
        policy.RequireRole("Vendedor"));
    
    options.AddPolicy("ApenasCompradores", policy =>
        policy.RequireRole("Comprador"));
    
    options.AddPolicy("ApenasAdmin", policy =>
        policy.RequireRole("Admin"));
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILogger<Program>>();

        try
        {
            bool canConnect = await context.Database.CanConnectAsync();
            
            if (!canConnect)
            {
                logger.LogInformation("Base de dados não existe. A criar e aplicar migrações...");
                await context.Database.MigrateAsync();
                logger.LogInformation("Base de dados criada e migrações aplicadas com sucesso.");
            }
            else
            {
                bool tablesExist = false;
                try
                {
                    await context.Database.ExecuteSqlRawAsync("SELECT TOP 0 1 FROM AspNetUsers");
                    tablesExist = true;
                    logger.LogInformation("Tabelas encontradas na base de dados.");
                }
                catch (Microsoft.Data.SqlClient.SqlException sqlEx) when (sqlEx.Number == 208)
                {
                    tablesExist = false;
                    logger.LogWarning("Tabelas não encontradas na base de dados. A forçar aplicação de migrações...");
                }
                catch (Exception ex)
                {
                    tablesExist = false;
                    logger.LogWarning(ex, "Erro ao verificar tabelas. A forçar aplicação de migrações...");
                }

                if (!tablesExist)
                {
                    logger.LogWarning("Base de dados existe mas tabelas não encontradas. A forçar aplicação de migrações...");
                    await context.Database.MigrateAsync();
                    logger.LogInformation("Migrações aplicadas com sucesso.");
                }
                else
                {
                    try
                    {
                        var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                        if (pendingMigrations.Any())
                        {
                            logger.LogInformation($"A aplicar {pendingMigrations.Count()} migração(ões) pendente(s)...");
                            await context.Database.MigrateAsync();
                            logger.LogInformation("Migrações aplicadas com sucesso.");
                        }
                        else
                        {
                            logger.LogInformation("Base de dados está atualizada. Nenhuma migração pendente.");
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Erro ao verificar migrações pendentes, mas tabelas existem. Continuando...");
                    }
                }
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlEx) when (sqlEx.Number == 2714 || sqlEx.Number == 1913)
        {
            logger.LogWarning($"Algumas tabelas já existem na base de dados. A base de dados pode já estar atualizada.");
            logger.LogInformation("Continuando com a inicialização...");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao verificar/aplicar migrações");
            try
            {
                logger.LogInformation("A tentar aplicar migrações mesmo com erro...");
                await context.Database.MigrateAsync();
                logger.LogInformation("Migrações aplicadas com sucesso após erro inicial.");
            }
            catch (Exception migrateEx)
            {
                logger.LogError(migrateEx, "Erro ao aplicar migrações após falha inicial");
                logger.LogInformation("A tentar continuar mesmo assim...");
            }
        }

        await DataSeeder.SeedTiposComunsAsync(context);
        await DataSeeder.SeedMarcasEModelosAsync(context, env);
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await SeedRoles.SeedAsync(roleManager);
        
        logger.LogInformation("Base de dados inicializada com sucesso.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocorreu um erro ao inicializar a Base de Dados.");
        
        if (ex.Message.Contains("Cannot open database") || ex.Message.Contains("Login failed"))
        {
            logger.LogError("ERRO DE CONEXÃO: Verifique se:");
            logger.LogError("  1. O SQL Server está a correr");
            logger.LogError("  2. A connection string está correta em appsettings.Development.json");
            logger.LogError("  3. O utilizador tem permissões para criar/acessar a base de dados");
            logger.LogError("  4. A base de dados 'MarketplaceVeiculos' existe ou pode ser criada");
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (app.Configuration.GetValue<bool>("UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

if (app.Environment.IsDevelopment())
{
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
            ctx.Context.Response.Headers.Append("Pragma", "no-cache");
            ctx.Context.Response.Headers.Append("Expires", "0");
        }
    });
}
else
{
    app.UseStaticFiles();
}

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

var httpPort = 5017;
try
{
    var urls = app.Configuration["ASPNETCORE_URLS"] ?? "";
    if (string.IsNullOrEmpty(urls))
    {
        urls = "http://0.0.0.0:5017";
    }
    
    var urlParts = urls.Split(';');
    foreach (var url in urlParts)
    {
        if (url.Contains("http://") && !url.Contains("https://") && url.Contains(":"))
        {
            var parts = url.Split(':');
            if (parts.Length >= 3)
            {
                var portStr = parts[2].Split('/')[0];
                if (int.TryParse(portStr, out var parsedPort))
                {
                    httpPort = parsedPort;
                    break;
                }
            }
        }
    }
}
catch { }

// Obtém IP local
string? localIp = null;
try
{
    var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
    var ipList = new List<string>();
    
    foreach (var ip in host.AddressList)
    {
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var ipStr = ip.ToString();
            if (!ipStr.StartsWith("127.") && 
                !ipStr.StartsWith("169.254.") &&
                !ipStr.StartsWith("172.24.") &&  // VMware
                !ipStr.StartsWith("172.17.") &&  // Docker
                !ipStr.StartsWith("192.168.56."))
            {
                ipList.Add(ipStr);
            }
        }
    }
    
    localIp = ipList.FirstOrDefault(ip => ip.StartsWith("192.168.")) 
              ?? ipList.FirstOrDefault();
}
catch { }

_ = Task.Run(async () =>
{
    await Task.Delay(1000);
    Console.WriteLine();
    Console.WriteLine("========================================");
    Console.WriteLine("   ✓ SERVIDOR CHASSOS INICIADO");
    Console.WriteLine("========================================");
    Console.WriteLine();
    Console.WriteLine($"   Local:    http://localhost:{httpPort}/");
    Console.WriteLine($"   Local:    http://127.0.0.1:{httpPort}/");
    if (!string.IsNullOrEmpty(localIp))
    {
        Console.WriteLine($"   Rede:     http://{localIp}:{httpPort}/");
    }
    Console.WriteLine();
    Console.WriteLine("========================================");
    Console.WriteLine();
});

app.Run();
