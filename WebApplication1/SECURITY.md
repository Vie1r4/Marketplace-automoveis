# Segurança e Autenticação - Chassos

Este documento explica como a autenticação e autorização estão implementadas no projeto Chassos.

## Autenticação vs Autorização

### Autenticação (Authentication)
**O que é:** Processo que verifica **QUEM** é o utilizador.

**Como funciona no projeto:**
- Utilizador fornece credenciais (email e password) na página de login
- Sistema verifica se as credenciais são válidas comparando com a base de dados
- Se válidas, cria um cookie de autenticação com as informações do utilizador (Claims)
- O cookie é usado em requisições subsequentes para identificar o utilizador

**Exemplo:**
```csharp
// No AccountController.cs - Login
var user = await _context.Autenticados.FirstOrDefaultAsync(u => u.Email == model.Email);
if (user != null && BCrypt.Verify(model.Password, user.PasswordHash))
{
    // Autenticação bem-sucedida - cria cookie
    await HttpContext.SignInAsync(...);
}
```

### Autorização (Authorization)
**O que é:** Processo que determina **O QUE** o utilizador pode fazer.

**Como funciona no projeto:**
- Após autenticação, o sistema verifica se o utilizador tem permissão para aceder a um recurso
- Utiliza **Políticas (Policies)** baseadas em **Claims** do utilizador
- Claims são informações sobre o utilizador (ex: TipoUtilizador = "Vendedor")

**Exemplo:**
```csharp
// No AnuncioController.cs
[Authorize(Policy = "ApenasVendedores")] // Apenas vendedores podem criar anúncios
public async Task<IActionResult> Create()
{
    // ...
}
```

## Políticas de Autorização

O projeto define três políticas principais:

1. **ApenasVendedores**: Apenas utilizadores com `TipoUtilizador = "Vendedor"` podem aceder
2. **ApenasCompradores**: Apenas utilizadores com `TipoUtilizador = "Comprador"` podem aceder
3. **ApenasAdmin**: Apenas utilizadores com `TipoUtilizador = "Admin"` podem aceder

### Como usar nos Controllers:

```csharp
// Proteger todo o controller
[Authorize(Policy = "ApenasVendedores")]
public class AnuncioController : Controller
{
    // Todas as ações requerem ser vendedor
}

// Proteger apenas uma ação específica
[Authorize(Policy = "ApenasCompradores")]
public async Task<IActionResult> CriarProposta(int anuncioId)
{
    // Apenas compradores podem criar propostas
}

// Proteger qualquer utilizador autenticado
[Authorize]
public async Task<IActionResult> VerPerfil()
{
    // Qualquer utilizador logado pode ver o perfil
}
```

## User Secrets - Gestão de Informações Sensíveis

**O que são User Secrets?**
User Secrets permitem armazenar informações confidenciais (senhas, chaves API) sem expô-las no código ou no Git.

### Configurar User Secrets:

1. **Configurar a senha do email:**
```bash
dotnet user-secrets set "EmailSettings:SmtpPassword" "sua-senha-aqui"
```

2. **Verificar se foi configurado:**
```bash
dotnet user-secrets list
```

3. **Remover um secret:**
```bash
dotnet user-secrets remove "EmailSettings:SmtpPassword"
```

### Por que usar User Secrets?

- ✅ Informações sensíveis não ficam no código
- ✅ Não são commitadas no Git
- ✅ Diferentes configurações para desenvolvimento e produção
- ✅ Segurança: apenas disponíveis localmente

## Estrutura de Claims

Quando um utilizador faz login, são criados os seguintes Claims:

- `ClaimTypes.Name`: Nome do utilizador (Username ou Email)
- `ClaimTypes.NameIdentifier`: ID do utilizador (AuthId)
- `TipoUtilizador`: Tipo de utilizador ("Vendedor", "Comprador", ou "Admin")

Estes Claims são usados para:
- Identificar o utilizador
- Aplicar políticas de autorização
- Personalizar a interface

## Página de Acesso Negado

Quando um utilizador tenta aceder a um recurso sem autorização, é redirecionado para `/Home/AccessDenied`.

Esta página explica:
- O que é autenticação vs autorização
- Por que o acesso foi negado
- Como proceder

## Boas Práticas Implementadas

1. ✅ **Senhas hasheadas**: Usa BCrypt para hash de passwords
2. ✅ **Cookies seguros**: Configurados com expiração e sliding expiration
3. ✅ **Autorização baseada em Claims**: Sistema flexível e seguro
4. ✅ **User Secrets**: Informações sensíveis não expostas
5. ✅ **Validação de estado da conta**: Verifica se conta está ativa antes de autenticar

## Exemplos de Uso

### Verificar se utilizador está autenticado:
```csharp
if (User.Identity != null && User.Identity.IsAuthenticated)
{
    // Utilizador está logado
}
```

### Obter ID do utilizador:
```csharp
var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
```

### Verificar tipo de utilizador:
```csharp
if (User.HasClaim("TipoUtilizador", "Vendedor"))
{
    // Utilizador é vendedor
}
```

### Verificar política:
```csharp
if (await AuthorizationService.AuthorizeAsync(User, "ApenasVendedores"))
{
    // Utilizador tem permissão
}
```

