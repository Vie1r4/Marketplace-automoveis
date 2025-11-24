# Chassos - Marketplace de Veículos

Plataforma web para compra e venda de veículos usados, desenvolvida em ASP.NET Core MVC.

## 📋 Requisitos

Antes de começar, certifique-se de que tem instalado:

- **.NET 8.0 SDK** ou superior ([Download](https://dotnet.microsoft.com/download))
- **SQL Server** (Express, Developer ou qualquer edição) ([Download SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads))
- **Visual Studio 2022** ou **Visual Studio Code** (opcional, mas recomendado)
- **Git** (para clonar o repositório)

## 🚀 Instalação e Configuração

### 1. Clonar o Repositório

```bash
git clone https://github.com/LabWeb25-26/PL1_G07.git
cd PL1_G07
```

### 2. Configurar a Base de Dados

#### ⚠️ IMPORTANTE: Se a base de dados já existir com dados antigos

Se a base de dados `MarketplaceVeiculos` já existir com o sistema antigo (IDs de utilizadores como `int`), precisa de executar o script SQL para alterar os tipos de dados:

1. Abra o **SQL Server Management Studio (SSMS)**
2. Conecte-se ao servidor `VIEIRA\SQLEXPRESS01` (ou o seu servidor)
3. Execute o script `WebApplication1/ALTER_USER_IDS_TO_STRING.sql`
   - Este script altera todas as colunas de User IDs de `int` para `nvarchar(450)`
   - **ATENÇÃO**: Se houver dados antigos, eles não serão compatíveis e precisarão ser removidos

#### Opção A: Criar nova base de dados (Recomendado para novos projetos)

1. Abra o **SQL Server Management Studio (SSMS)** ou **Azure Data Studio**
2. Conecte-se ao seu servidor SQL Server (geralmente `localhost\SQLEXPRESS` ou `VIEIRA\SQLEXPRESS01`)
3. Crie uma nova base de dados chamada `MarketplaceVeiculos`:

```sql
CREATE DATABASE MarketplaceVeiculos;
```

#### Opção B: Usar SQL Server LocalDB

Se estiver a usar LocalDB, a base de dados será criada automaticamente na primeira execução.

### 3. Configurar a Connection String

**Opção A: Usar appsettings.Development.json (Recomendado para desenvolvimento)**

O ficheiro `appsettings.Development.json` já tem uma connection string pré-configurada. Se o seu servidor SQL Server for diferente, edite este ficheiro:

1. Abra `WebApplication1/appsettings.Development.json`
2. Altere a connection string se necessário (padrão: `Server=.\\SQLEXPRESS`)

**Opção B: Configurar appsettings.json**

1. Se não existir, copie `WebApplication1/appsettings.example.json` para `WebApplication1/appsettings.json`:
   ```bash
   cd WebApplication1
   copy appsettings.example.json appsettings.json
   ```
   (O script `SETUP.bat` faz isto automaticamente)

2. Abra o ficheiro `WebApplication1/appsettings.json`
3. Altere a connection string para corresponder ao seu servidor SQL Server:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=SEU_SERVIDOR;Database=MarketplaceVeiculos;Integrated Security=True;TrustServerCertificate=True;"
  }
}
```

**Exemplos de connection strings:**

- SQL Server Express: `Server=localhost\\SQLEXPRESS;Database=MarketplaceVeiculos;Integrated Security=True;TrustServerCertificate=True;`
- SQL Server LocalDB: `Server=(localdb)\\mssqllocaldb;Database=MarketplaceVeiculos;Integrated Security=True;TrustServerCertificate=True;`
- SQL Server com autenticação SQL: `Server=localhost;Database=MarketplaceVeiculos;User Id=seu_usuario;Password=sua_senha;TrustServerCertificate=True;`

### 4. Configurar Email (Opcional)

Para funcionalidades de email (notificações), configure no `appsettings.Development.json`:

```json
{
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "SmtpUsername": "seu-email@gmail.com",
    "SmtpPassword": "sua-senha-app", // Use App Password do Gmail
    "EnableSsl": true,
    "FromEmail": "seu-email@gmail.com",
    "FromName": "Chassos",
    "BaseUrl": "https://localhost:7221"
  }
}
```

**Nota:** Para Gmail, é necessário criar uma "App Password" nas configurações da conta Google.

### 5. Aplicar Migrações da Base de Dados

Abra um terminal na pasta do projeto e execute:

```bash
cd WebApplication1
dotnet ef database update
```

**Nota:** O projeto usa apenas `ApplicationDbContext` que inclui Identity e todas as tabelas do marketplace.

**Se não tiver o Entity Framework Tools instalado:**

```bash
dotnet tool install --global dotnet-ef
```

### 6. Executar o Projeto

```bash
cd WebApplication1
dotnet restore
dotnet run
```

Ou no Visual Studio:
- Pressione `F5` ou clique em "Start Debugging"

O projeto estará disponível em:
- **HTTP:** `http://localhost:5000` ou `http://localhost:5001`
- **HTTPS:** `https://localhost:7221` (porta pode variar)

## 👤 Criar Primeiro Administrador

Na primeira execução, aceda a:

```
https://localhost:7221/Admin/CreateFirstAdmin
```

Crie a conta do primeiro administrador do sistema.

## 📁 Estrutura do Projeto

```
PL1_G07/
├── WebApplication1/          # Projeto principal
│   ├── Controllers/          # Controladores MVC
│   ├── Models/               # Modelos de dados
│   ├── Views/                # Views Razor
│   ├── Services/             # Serviços (Email, Logging)
│   ├── Data/                 # Contextos e Seeders
│   ├── Migrations/           # Migrações do Entity Framework
│   └── wwwroot/              # Ficheiros estáticos (CSS, JS, imagens)
└── README.md                 # Este ficheiro
```

## 🔑 Funcionalidades Principais

- ✅ **Autenticação e Autorização** (ASP.NET Identity)
- ✅ **Gestão de Anúncios** (Criar, Editar, Apagar)
- ✅ **Sistema de Propostas** (Compradores fazem propostas aos vendedores)
- ✅ **Mensagens** (Chat entre compradores e vendedores)
- ✅ **Favoritos** (Guardar anúncios favoritos)
- ✅ **Painel de Administração** (Gestão de utilizadores, anúncios, logs)
- ✅ **Notificações por Email** (Opcional)

## 🛠️ Tecnologias Utilizadas

- **ASP.NET Core 8.0 MVC**
- **Entity Framework Core**
- **SQL Server**
- **ASP.NET Identity**
- **Bootstrap 5**
- **jQuery**
- **Bootstrap Icons**

## ⚙️ Configurações Avançadas

### Alterar Porta de Execução

Edite `Properties/launchSettings.json`:

```json
{
  "applicationUrl": "https://localhost:7221;http://localhost:5000"
}
```

### Configurar User Secrets (Recomendado para Produção)

Para guardar credenciais sensíveis de forma segura:

```bash
cd WebApplication1
dotnet user-secrets set "EmailSettings:SmtpPassword" "sua-senha"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "sua-connection-string"
```

## 🐛 Resolução de Problemas

### Erro: "Cannot open database"

- Verifique se o SQL Server está a correr
- Confirme que a connection string está correta
- Certifique-se de que a base de dados existe

### Erro: "Migration not found"

Execute:
```bash
cd WebApplication1
dotnet ef migrations list
```

### Erro: "Port already in use"

Altere a porta no `launchSettings.json` ou pare o processo que está a usar a porta.

## 📝 Notas Importantes

- O projeto usa **um único contexto de base de dados**:
  - `ApplicationDbContext` - Inclui Identity (autenticação) e todas as tabelas do marketplace

- **Primeira execução:** Certifique-se de aplicar as migrações com `dotnet ef database update`

- **Ambiente de desenvolvimento:** As configurações estão em `appsettings.Development.json`

- **Produção:** Use variáveis de ambiente ou User Secrets para credenciais sensíveis

- **Configuração inicial:** Se não tiver `appsettings.json`, copie `appsettings.example.json` e configure a connection string

## 🌐 Servir o Site para Outros Computadores

Quer permitir que outras pessoas acedam ao site a partir do seu computador?

**Resumo rápido:**
- **Rede local:** Execute `SERVIR-NA-REDE.bat` e partilhe o IP que aparece no console
- **Internet:** Use ngrok ou configure port forwarding no router
- **Hot Reload:** O servidor atualiza automaticamente quando fazes alterações no código
- **Auto-refresh:** Os browsers conectados recarregam automaticamente quando há mudanças

## 👥 Contribuidores

- Equipa PL1_G07

## 📄 Licença

Este projeto foi desenvolvido para fins académicos.

---

**Desenvolvido com ❤️ usando ASP.NET Core**

