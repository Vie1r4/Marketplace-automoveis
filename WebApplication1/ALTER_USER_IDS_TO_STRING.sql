-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio
-- Este script remove temporariamente as foreign keys, primary keys, altera os tipos, e depois recria tudo

USE MarketplaceVeiculos;
GO

-- ===================================================================
-- PASSO 1: Remover TODAS as Foreign Keys, Constraints, Índices e Primary Keys
-- ===================================================================

PRINT 'PASSO 1: Removendo TODAS as dependências...';
GO

-- Remover TODAS as Foreign Keys dinamicamente
DECLARE @sql NVARCHAR(MAX) = '';
SELECT @sql = @sql + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(fk.name) + ';' + CHAR(13)
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fk.object_id = fkc.constraint_object_id
WHERE (OBJECT_NAME(fkc.referenced_object_id) IN ('Comprador', 'Vendedor', 'Admin', 'AspNetUsers')
   OR COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) IN ('CompradorID', 'VendedorID', 'AdminID', 'Id'))
   OR (COL_NAME(fkc.parent_object_id, fkc.parent_column_id) IN ('CompradorID', 'VendedorID', 'AdminID', 'RemetenteID', 'DestinatarioID', 'AuthID')
       AND OBJECT_NAME(fkc.parent_object_id) IN ('Conversa', 'AvaliacaoVendedor', 'Favorito', 'Proposta', 'Anuncio', 'Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin'));

IF LEN(@sql) > 0
BEGIN
    PRINT 'Removendo Foreign Keys...';
    EXEC sp_executesql @sql;
    SET @sql = '';
END
GO

-- Remover TODAS as Constraints UNIQUE (incluindo índices únicos)
DECLARE @sql2 NVARCHAR(MAX) = '';
SELECT @sql2 = @sql2 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.key_constraints
WHERE type = 'UQ'
  AND OBJECT_NAME(parent_object_id) IN ('Favorito', 'Conversa', 'AvaliacaoVendedor', 'Proposta', 'Anuncio', 'Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin');

IF LEN(@sql2) > 0
BEGIN
    PRINT 'Removendo Constraints UNIQUE...';
    EXEC sp_executesql @sql2;
    SET @sql2 = '';
END
GO

-- Remover Primary Keys explicitamente (se ainda existirem)
IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Comprador') AND type = 'PK')
BEGIN
    DECLARE @pkComprador NVARCHAR(128);
    SELECT @pkComprador = name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Comprador') AND type = 'PK';
    EXEC('ALTER TABLE [Comprador] DROP CONSTRAINT ' + QUOTENAME(@pkComprador));
    PRINT 'Primary Key removida da tabela Comprador.';
END
GO

IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Vendedor') AND type = 'PK')
BEGIN
    DECLARE @pkVendedor NVARCHAR(128);
    SELECT @pkVendedor = name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Vendedor') AND type = 'PK';
    EXEC('ALTER TABLE [Vendedor] DROP CONSTRAINT ' + QUOTENAME(@pkVendedor));
    PRINT 'Primary Key removida da tabela Vendedor.';
END
GO

IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Admin') AND type = 'PK')
BEGIN
    DECLARE @pkAdmin NVARCHAR(128);
    SELECT @pkAdmin = name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Admin') AND type = 'PK';
    EXEC('ALTER TABLE [Admin] DROP CONSTRAINT ' + QUOTENAME(@pkAdmin));
    PRINT 'Primary Key removida da tabela Admin.';
END
GO

-- Remover TODOS os índices únicos da tabela Favorito (qualquer nome)
DECLARE @sql3 NVARCHAR(MAX) = '';
SELECT @sql3 = @sql3 + 'ALTER TABLE [Favorito] DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.key_constraints
WHERE parent_object_id = OBJECT_ID('Favorito')
  AND type = 'UQ';

IF LEN(@sql3) > 0
BEGIN
    PRINT 'Removendo índice único da tabela Favorito...';
    EXEC sp_executesql @sql3;
    SET @sql3 = '';
END
GO

-- Verificar e remover índice único específico se ainda existir
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'UQ_Favorito_Comprador_Anuncio' AND object_id = OBJECT_ID('Favorito'))
BEGIN
    ALTER TABLE [Favorito] DROP CONSTRAINT [UQ_Favorito_Comprador_Anuncio];
    PRINT 'Índice único UQ_Favorito_Comprador_Anuncio removido.';
END
GO

-- ===================================================================
-- PASSO 2: Alterar tipos de dados das colunas
-- ===================================================================

PRINT 'PASSO 2: Alterando tipos de dados...';
GO

-- Primeiro: Alterar colunas que NÃO são Primary Keys
-- Conversa
ALTER TABLE [Conversa] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
ALTER TABLE [Conversa] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
GO

-- AvaliacaoVendedor
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
ALTER TABLE [AvaliacaoVendedor] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Favorito
ALTER TABLE [Favorito] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Proposta
ALTER TABLE [Proposta] ALTER COLUMN [CompradorID] NVARCHAR(450) NULL;
GO

-- Anuncio
ALTER TABLE [Anuncio] ALTER COLUMN [VendedorID] NVARCHAR(450) NULL;
GO

-- Mensagem
ALTER TABLE [Mensagem] ALTER COLUMN [RemetenteID] NVARCHAR(450) NULL;
ALTER TABLE [Mensagem] ALTER COLUMN [DestinatarioID] NVARCHAR(450) NULL;
GO

-- LogAcoes
ALTER TABLE [LogAcoes] ALTER COLUMN [AuthID] NVARCHAR(450) NULL;
GO

-- Depois: Alterar colunas que SÃO Primary Keys (Comprador, Vendedor, Admin)
-- Comprador
ALTER TABLE [Comprador] ALTER COLUMN [CompradorID] NVARCHAR(450) NOT NULL;
GO

-- Vendedor
ALTER TABLE [Vendedor] ALTER COLUMN [VendedorID] NVARCHAR(450) NOT NULL;
GO

-- Admin
ALTER TABLE [Admin] ALTER COLUMN [AdminID] NVARCHAR(450) NOT NULL;
GO

-- ===================================================================
-- PASSO 3: Recriar Primary Keys
-- ===================================================================

PRINT 'PASSO 3: Recriando Primary Keys...';
GO

-- Recriar Primary Key da tabela Comprador
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Comprador') AND type = 'PK')
BEGIN
    ALTER TABLE [Comprador] ADD CONSTRAINT [PK_Comprador_CompradorID] PRIMARY KEY ([CompradorID]);
    PRINT 'Primary Key recriada na tabela Comprador.';
END
GO

-- Recriar Primary Key da tabela Vendedor
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Vendedor') AND type = 'PK')
BEGIN
    ALTER TABLE [Vendedor] ADD CONSTRAINT [PK_Vendedor_VendedorID] PRIMARY KEY ([VendedorID]);
    PRINT 'Primary Key recriada na tabela Vendedor.';
END
GO

-- Recriar Primary Key da tabela Admin
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Admin') AND type = 'PK')
BEGIN
    ALTER TABLE [Admin] ADD CONSTRAINT [PK_Admin_AdminID] PRIMARY KEY ([AdminID]);
    PRINT 'Primary Key recriada na tabela Admin.';
END
GO

-- ===================================================================
-- PASSO 4: Recriar Foreign Keys
-- ===================================================================

PRINT 'PASSO 4: Recriando Foreign Keys...';
GO

-- Recriar Foreign Keys da tabela Conversa
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Comprador_CompradorID')
BEGIN
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Conversa_Comprador_CompradorID recriada.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Vendedor_VendedorID')
BEGIN
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Conversa_Vendedor_VendedorID recriada.';
END
GO

-- Recriar Foreign Keys da tabela AvaliacaoVendedor
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Vendedor_VendedorID')
BEGIN
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_AvaliacaoVendedor_Vendedor_VendedorID recriada.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Comprador_CompradorID')
BEGIN
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_AvaliacaoVendedor_Comprador_CompradorID recriada.';
END
GO

-- Recriar Foreign Keys da tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Favorito_Comprador_CompradorID')
BEGIN
    ALTER TABLE [Favorito] ADD CONSTRAINT [FK_Favorito_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Favorito_Comprador_CompradorID recriada.';
END
GO

-- Recriar Foreign Keys da tabela Proposta
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Proposta_Comprador_CompradorID')
BEGIN
    ALTER TABLE [Proposta] ADD CONSTRAINT [FK_Proposta_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Proposta_Comprador_CompradorID recriada.';
END
GO

-- Recriar Foreign Keys da tabela Anuncio
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Anuncio_Vendedor_VendedorID')
BEGIN
    ALTER TABLE [Anuncio] ADD CONSTRAINT [FK_Anuncio_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Anuncio_Vendedor_VendedorID recriada.';
END
GO

-- Recriar Foreign Keys da tabela Mensagem
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_RemetenteID')
BEGIN
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_RemetenteID] 
        FOREIGN KEY ([RemetenteID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Mensagem_AspNetUsers_RemetenteID recriada.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_DestinatarioID')
BEGIN
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_DestinatarioID] 
        FOREIGN KEY ([DestinatarioID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
    PRINT 'Foreign Key FK_Mensagem_AspNetUsers_DestinatarioID recriada.';
END
GO

-- Recriar Foreign Keys da tabela LogAcoes
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_LogAcoes_AspNetUsers_AuthID')
BEGIN
    ALTER TABLE [LogAcoes] ADD CONSTRAINT [FK_LogAcoes_AspNetUsers_AuthID] 
        FOREIGN KEY ([AuthID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL;
    PRINT 'Foreign Key FK_LogAcoes_AspNetUsers_AuthID recriada.';
END
GO

-- Recriar Foreign Keys das tabelas Comprador, Vendedor, Admin
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Comprador_AspNetUsers_CompradorID')
BEGIN
    ALTER TABLE [Comprador] ADD CONSTRAINT [FK_Comprador_AspNetUsers_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
    PRINT 'Foreign Key FK_Comprador_AspNetUsers_CompradorID recriada.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Vendedor_AspNetUsers_VendedorID')
BEGIN
    ALTER TABLE [Vendedor] ADD CONSTRAINT [FK_Vendedor_AspNetUsers_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
    PRINT 'Foreign Key FK_Vendedor_AspNetUsers_VendedorID recriada.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Admin_AspNetUsers_AdminID')
BEGIN
    ALTER TABLE [Admin] ADD CONSTRAINT [FK_Admin_AspNetUsers_AdminID] 
        FOREIGN KEY ([AdminID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
    PRINT 'Foreign Key FK_Admin_AspNetUsers_AdminID recriada.';
END
GO

-- ===================================================================
-- PASSO 5: Recriar Constraint UNIQUE na tabela Favorito
-- ===================================================================

PRINT 'PASSO 5: Recriando Constraint UNIQUE...';
GO

-- Verificar se já existe e remover se necessário
IF EXISTS (SELECT * FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Favorito') AND type = 'UQ')
BEGIN
    DECLARE @uqName NVARCHAR(128);
    SELECT @uqName = name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID('Favorito') AND type = 'UQ';
    DECLARE @dropSql NVARCHAR(MAX) = 'ALTER TABLE [Favorito] DROP CONSTRAINT ' + QUOTENAME(@uqName);
    EXEC sp_executesql @dropSql;
    PRINT 'Constraint UNIQUE existente removida da tabela Favorito.';
END
GO

-- Recriar Constraint UNIQUE na tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'UQ_Favorito_Comprador_Anuncio' AND parent_object_id = OBJECT_ID('Favorito'))
BEGIN
    ALTER TABLE [Favorito] ADD CONSTRAINT [UQ_Favorito_Comprador_Anuncio] 
        UNIQUE ([CompradorID], [AnuncioID]);
    PRINT 'Constraint UNIQUE recriada na tabela Favorito.';
END
GO

PRINT '';
PRINT '========================================';
PRINT 'Script executado com sucesso!';
PRINT 'Todas as colunas de User IDs foram alteradas de INT para NVARCHAR(450).';
PRINT '========================================';
GO
