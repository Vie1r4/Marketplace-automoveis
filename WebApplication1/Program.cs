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

// ===================================================================
// USER SECRETS - Gestao de Informacoes Sensiveis
// ===================================================================
// User Secrets permite armazenar informacoes confidenciais (senhas, 
// chaves API) sem expo-las no codigo ou no repositorio Git.
//
// Para configurar a senha do email, execute no terminal:
// dotnet user-secrets set "EmailSettings:SmtpPassword" "sua-senha-aqui"
//
// As User Secrets sao armazenadas apenas localmente e nunca sao
// commitadas no Git, garantindo seguranca.
// ===================================================================

// --- Configuracao da Base de Dados ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Contexto único - inclui Identity e todas as tabelas do marketplace
// Usamos QuerySplittingBehavior.SplitQuery para evitar queries gigantes
// quando existem vários Includes de coleções (melhor performance e elimina warnings 20504).
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
        sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// --- Configuracao do Servico de Email ---
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// --- Configuracao do Servico de Logging ---
builder.Services.AddScoped<ILoggingService, LoggingService>();

// --- Configuracao do Data Protection (para cookies e sessao) ---
// Persiste as chaves de criptografia num diretorio local para evitar erros entre execucoes
var dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "DataProtection-Keys");
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("Chassos")
    .SetDefaultKeyLifetime(TimeSpan.FromDays(90)); // Chaves válidas por 90 dias

// Encriptar as chaves usando DPAPI (Windows) - apenas em Windows
if (OperatingSystem.IsWindows())
{
    dataProtectionBuilder.ProtectKeysWithDpapi();
}

// ===================================================================
// AUTENTICACAO E AUTORIZACAO - ASP.NET Core Security
// ===================================================================
// 
// AUTENTICACAO (Authentication):
// ------------------------------
// Processo que verifica QUEM e o utilizador (identidade).
// Exemplo: Login com email/password verifica se as credenciais sao validas.
// 
// AUTORIZACAO (Authorization):
// ---------------------------
// Processo que determina O QUE o utilizador pode fazer (permissoes).
// Exemplo: Verificar se um utilizador tem permissao para criar anuncios.
//
// ===================================================================

// ===================================================================
// ASP.NET IDENTITY - Configuracao seguindo o Tutorial Class 8
// ===================================================================
// Configura o Identity com Roles (seguindo o tutorial)
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // Configuracoes de senha
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    
    // Configuracoes de utilizador
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = false;
})
    .AddRoles<IdentityRole>() // Adiciona suporte para Roles (Admin, Client, etc.)
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Configurar caminhos do Identity
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Home/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// --- Configuracao da AUTORIZACAO (Politicas de Acesso) ---
// Define QUEM pode fazer O QUE atraves de Roles e Policies
builder.Services.AddAuthorization(options =>
{
    // Politicas baseadas em Roles (seguindo o tutorial)
    options.AddPolicy("ApenasVendedores", policy =>
        policy.RequireRole("Vendedor"));
    
    options.AddPolicy("ApenasCompradores", policy =>
        policy.RequireRole("Comprador"));
    
    options.AddPolicy("ApenasAdmin", policy =>
        policy.RequireRole("Admin"));
});


builder.Services.AddControllersWithViews();

var app = builder.Build();

// --- APLICAR MIGRAÇÕES E EXECUTAR O SEEDER ---
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILogger<Program>>();

        // Verificar e aplicar migrações pendentes (cria a base de dados se não existir)
        try
        {
            // Verificar se há migrações pendentes antes de aplicar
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
        catch (Microsoft.Data.SqlClient.SqlException sqlEx) when (sqlEx.Number == 2714 || sqlEx.Number == 1913)
        {
            // Erro 2714 = "There is already an object named 'X' in the database"
            // Erro 1913 = "The operation failed because an index or statistics already exists"
            logger.LogWarning($"Algumas tabelas já existem na base de dados. A base de dados pode já estar atualizada.");
            logger.LogInformation("Continuando com a inicialização...");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao verificar/aplicar migrações");
            logger.LogInformation("A tentar continuar mesmo assim...");
        }

        // 1. Chama o Seeder de Tipos Comuns
        await DataSeeder.SeedTiposComunsAsync(context);

        // 2. Chama o Seeder de Marcas/Modelos (que usa o JSON)
        await DataSeeder.SeedMarcasEModelosAsync(context, env);
        
        // 3. Seed dos Roles do Identity
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await SeedRoles.SeedAsync(roleManager);
        
        logger.LogInformation("Base de dados inicializada com sucesso.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocorreu um erro ao inicializar a Base de Dados.");
        
        // Se for erro de conexão, dar instruções mais claras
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
// --- FIM DO SEEDER ---


// --- Configurar o HTTP request pipeline ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Apenas redirecionar HTTPS se estiver configurado
if (app.Configuration.GetValue<bool>("UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

// Configurar cache para ficheiros estáticos em desenvolvimento (para auto-refresh funcionar)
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

// IMPORTANTE: UseAuthentication() deve vir ANTES de UseAuthorization()
app.UseAuthentication();  // Verifica QUEM e o utilizador
app.UseAuthorization();   // Verifica O QUE o utilizador pode fazer

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Mapear as rotas do Identity (seguindo o tutorial)
app.MapRazorPages();

// Mostrar informações de acesso no console após o servidor iniciar
var httpPort = 5017; // Porta HTTP padrão

// Tentar obter a porta HTTP das URLs configuradas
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

// Obter IP local (método melhorado - ignora IPs virtuais)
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
            // Ignorar IPs de loopback, link-local e redes virtuais comuns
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
    
    // Preferir IPs que começam com 192.168 (rede local comum)
    localIp = ipList.FirstOrDefault(ip => ip.StartsWith("192.168.")) 
              ?? ipList.FirstOrDefault();
}
catch { }

// Mostrar informações no console (após app.Run() iniciar)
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
