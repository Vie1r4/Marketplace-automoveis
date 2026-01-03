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

// Configuração da BD
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Contexto único com Identity e todas as tabelas
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
        sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// Serviço de Email
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// Serviço de Logging
builder.Services.AddScoped<ILoggingService, LoggingService>();

// Data Protection (cookies e sessão)
var dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "DataProtection-Keys");
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("Chassos")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90));

// Encripta chaves no Windows
if (OperatingSystem.IsWindows())
{
    dataProtectionBuilder.ProtectKeysWithDpapi();
}

// ASP.NET Identity com Roles
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // Senha
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    
    // Utilizador
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Caminhos do Identity
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// Políticas de autorização
builder.Services.AddAuthorization(options =>
{
    // Políticas por Roles
    options.AddPolicy("ApenasVendedores", policy =>
        policy.RequireRole("Vendedor"));
    
    options.AddPolicy("ApenasCompradores", policy =>
        policy.RequireRole("Comprador"));
    
    options.AddPolicy("ApenasAdmin", policy =>
        policy.RequireRole("Admin"));
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

// Aplica migrações e executa seeder
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILogger<Program>>();

        // Aplica migrações pendentes
        try
        {
            // Verifica se a base de dados pode conectar
            bool canConnect = await context.Database.CanConnectAsync();
            
            if (!canConnect)
            {
                logger.LogInformation("Base de dados não existe. A criar e aplicar migrações...");
                await context.Database.MigrateAsync();
                logger.LogInformation("Base de dados criada e migrações aplicadas com sucesso.");
            }
            else
            {
                // Verifica se as tabelas existem tentando aceder a uma tabela crítica
                bool tablesExist = false;
                try
                {
                    // Tenta fazer uma query simples numa tabela que deveria existir
                    await context.Database.ExecuteSqlRawAsync("SELECT TOP 0 1 FROM AspNetUsers");
                    tablesExist = true;
                    logger.LogInformation("Tabelas encontradas na base de dados.");
                }
                catch (Microsoft.Data.SqlClient.SqlException sqlEx) when (sqlEx.Number == 208)
                {
                    // Erro 208 = Invalid object name (tabela não existe)
                    tablesExist = false;
                    logger.LogWarning("Tabelas não encontradas na base de dados. A forçar aplicação de migrações...");
                }
                catch (Exception ex)
                {
                    // Outros erros - assume que não existem para segurança
                    tablesExist = false;
                    logger.LogWarning(ex, "Erro ao verificar tabelas. A forçar aplicação de migrações...");
                }

                // Se as tabelas não existem, sempre aplicar migrações
                if (!tablesExist)
                {
                    logger.LogWarning("Base de dados existe mas tabelas não encontradas. A forçar aplicação de migrações...");
                    await context.Database.MigrateAsync();
                    logger.LogInformation("Migrações aplicadas com sucesso.");
                }
                else
                {
                    // Se as tabelas existem, verifica migrações pendentes normalmente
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
            // Erro quando tabelas já existem
            logger.LogWarning($"Algumas tabelas já existem na base de dados. A base de dados pode já estar atualizada.");
            logger.LogInformation("Continuando com a inicialização...");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao verificar/aplicar migrações");
            // Tenta aplicar migrações mesmo assim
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
        
        // Erro de conexão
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
// HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Redireciona HTTPS se configurado
if (app.Configuration.GetValue<bool>("UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

// Cache para ficheiros estáticos em dev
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

// UseAuthentication antes de UseAuthorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Rotas do Identity
app.MapRazorPages();

// Mostra informações no console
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
            // Ignora IPs virtuais
            if (!ipStr.StartsWith("127.") && 
                !ipStr.StartsWith("169.254.") &&
                !ipStr.StartsWith("172.24.") &&  // VMware
                !ipStr.StartsWith("172.17.") &&  // Docker
                !ipStr.StartsWith("192.168.56.")) // VirtualBox
            {
                ipList.Add(ipStr);
            }
        }
    }
    
    // Prefere IPs 192.168
    localIp = ipList.FirstOrDefault(ip => ip.StartsWith("192.168.")) 
              ?? ipList.FirstOrDefault();
}
catch { }

// Mostra informações após iniciar
_ = Task.Run(async () =>
{
    await Task.Delay(1000); // Aguardar servidor iniciar completamente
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
