# Chassos - Marketplace de Veículos

Projeto de marketplace para compra e venda de veículos usados feito em ASP.NET Core MVC.

## Requisitos

Precisas de:
- .NET 8.0 SDK
- SQL Server (Express ou LocalDB)
- Visual Studio ou VS Code (opcional)

## Como instalar

1. Clona o repositório:
```bash
git clone https://github.com/LabWeb25-26/PL1_G07.git
cd PL1_G07
```

2. Configura a base de dados:
   - Abre o SQL Server Management Studio
   - Cria uma base de dados chamada `MarketplaceVeiculos`
   - Ou usa LocalDB que cria automaticamente

3. Configura a connection string:
   - Edita `WebApplication1/appsettings.Development.json`
   - Muda a connection string para o teu servidor SQL Server
   - Exemplo: `Server=localhost\\SQLEXPRESS;Database=MarketplaceVeiculos;Integrated Security=True;TrustServerCertificate=True;`

4. Aplica as migrações:
```bash
cd WebApplication1
dotnet ef database update
```

Se não tiveres o EF Tools:
```bash
dotnet tool install --global dotnet-ef
```

5. Corre o projeto:
```bash
dotnet restore
dotnet run
```

Ou simplesmente carrega F5 no Visual Studio.

O site vai abrir em `https://localhost:7221` (a porta pode variar).

## Criar primeiro admin

Na primeira vez que correres, vai a:
```
https://localhost:7221/Admin/CreateFirstAdmin
```

## Funcionalidades

- Registo e login de utilizadores
- Criar e gerir anúncios de veículos
- Sistema de propostas entre compradores e vendedores
- Chat/mensagens entre utilizadores
- Favoritos
- Painel de administração

## Tecnologias

- ASP.NET Core 8.0 MVC
- Entity Framework Core
- SQL Server
- ASP.NET Identity
- Bootstrap 5

## Estrutura do projeto

```
WebApplication1/
├── Controllers/     # Controladores
├── Models/          # Modelos
├── Views/           # Views
├── Services/        # Serviços
├── Data/            # Contexto da BD
└── Migrations/      # Migrações EF
```

## Problemas comuns

**Erro ao abrir a base de dados:**
- Verifica se o SQL Server está a correr
- Confirma a connection string

**Porta já em uso:**
- Muda a porta no `launchSettings.json`

## Notas

- O projeto usa um único contexto de BD (`ApplicationDbContext`)
- As configurações de desenvolvimento estão em `appsettings.Development.json`
- Para servir na rede local, corre o `SERVIR-NA-REDE.bat`

