# Guia de Migração para ASP.NET Identity

Este projeto foi migrado para usar ASP.NET Identity seguindo o Tutorial Class 8, mantendo compatibilidade com o sistema anterior.

## Estado Atual

### ✅ Implementado

1. **ASP.NET Identity configurado** com Roles (Admin, Vendedor, Comprador)
2. **Páginas Identity criadas** (Login, Register, Logout)
3. **SeedRoles** - Cria roles automaticamente
4. **Compatibilidade mantida** - Sistema antigo ainda funciona

### ⚠️ Ação Necessária

**Criar migração do Identity:**

```bash
cd WebApplication1
dotnet ef migrations add AddIdentityTables --context ApplicationDbContext
dotnet ef database update --context ApplicationDbContext
```

Isso criará as tabelas do Identity:
- `AspNetUsers`
- `AspNetRoles`
- `AspNetUserRoles`
- `AspNetUserClaims`
- etc.

## Como Funciona

### Sistema Duplo (Temporário)

O projeto mantém **ambos os sistemas** funcionando:

1. **Sistema Antigo (Autenticado):**
   - Tabela `Autenticado` com IDs int
   - AccountController customizado
   - Claims-based authorization

2. **Sistema Novo (Identity):**
   - Tabelas `AspNetUsers` com IDs string
   - Páginas Identity (Areas/Identity/Pages/Account)
   - Roles-based authorization

### Rotas de Login

- **Sistema Antigo:** `/Account/Login` (ainda funciona)
- **Sistema Novo:** `/Identity/Account/Login` (recomendado)

### Autorização

As políticas funcionam com ambos:
- `[Authorize(Policy = "ApenasVendedores")]` - Funciona com Roles E Claims
- `User.IsInRole("Vendedor")` - Para Identity
- `User.HasClaim("TipoUtilizador", "Vendedor")` - Para sistema antigo

## Migração de Dados (Opcional)

Para migrar utilizadores existentes da tabela `Autenticado` para `AspNetUsers`:

1. Descomente a linha no `Program.cs`:
```csharp
await MigrateUsersToIdentity.MigrateAsync(context, userManager, roleManager);
```

2. Execute a aplicação uma vez para migrar os dados

**Nota:** Como Identity usa string IDs e as tabelas Vendedor/Comprador usam int, será necessário criar uma estratégia de mapeamento.

## Próximos Passos

1. ✅ Criar migração do Identity
2. ⏳ Testar login/registro com Identity
3. ⏳ Migrar dados existentes (se necessário)
4. ⏳ Atualizar controllers para usar UserManager quando possível
5. ⏳ Remover sistema antigo (quando todos os utilizadores estiverem migrados)

## Estrutura de Roles

- **Admin** - Administradores do sistema
- **Vendedor** - Utilizadores que vendem veículos
- **Comprador** - Utilizadores que compram veículos

## Compatibilidade

O projeto mantém compatibilidade total com o sistema anterior. Utilizadores antigos podem continuar a usar `/Account/Login` enquanto novos utilizadores usam `/Identity/Account/Register`.

