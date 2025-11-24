-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio
-- Este script remove temporariamente as foreign keys, altera os tipos, e depois recria as foreign keys

USE MarketplaceVeiculos;
GO

-- ===================================================================
-- PASSO 1: Remover TODAS as Foreign Keys, Constraints e Índices que referenciam User IDs
-- ===================================================================

PRINT 'PASSO 1: Removendo Foreign Keys, Constraints e Índices...';
GO

-- Remover Foreign Keys dinamicamente (encontra todas, independente do nome)
DECLARE @sql NVARCHAR(MAX) = '';

-- Remover TODAS as Foreign Keys que referenciam User IDs (busca mais abrangente)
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

-- Remover Constraints UNIQUE (incluindo o da tabela Favorito)
DECLARE @sql2 NVARCHAR(MAX) = '';
SELECT @sql2 = @sql2 + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) 
    + '.' + QUOTENAME(OBJECT_NAME(parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.key_constraints
WHERE type = 'UQ'
  AND OBJECT_NAME(parent_object_id) IN ('Favorito', 'Conversa', 'AvaliacaoVendedor', 'Proposta', 'Anuncio', 'Mensagem', 'LogAcoes', 'Comprador', 'Vendedor', 'Admin')
  AND name LIKE 'UQ__%';

IF LEN(@sql2) > 0
BEGIN
    PRINT 'Removendo Constraints UNIQUE...';
    EXEC sp_executesql @sql2;
    SET @sql2 = '';
END
GO

-- ===================================================================
-- PASSO 2: Alterar tipos de dados das colunas (ORDEM IMPORTANTE!)
-- Primeiro as colunas que NÃO são Primary Keys, depois as Primary Keys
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
-- Estas precisam ser alteradas por último porque outras tabelas referenciam-nas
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
-- PASSO 3: Recriar Foreign Keys (usando ON DELETE NO ACTION para evitar cascade paths)
-- ===================================================================

PRINT 'PASSO 3: Recriando Foreign Keys...';
GO

-- Recriar Foreign Keys da tabela Conversa
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Comprador_CompradorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Vendedor_VendedorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela AvaliacaoVendedor
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Vendedor_VendedorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Comprador_CompradorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Favorito_Comprador_CompradorID')
    ALTER TABLE [Favorito] ADD CONSTRAINT [FK_Favorito_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Proposta
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Proposta_Comprador_CompradorID')
    ALTER TABLE [Proposta] ADD CONSTRAINT [FK_Proposta_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Anuncio
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Anuncio_Vendedor_VendedorID')
    ALTER TABLE [Anuncio] ADD CONSTRAINT [FK_Anuncio_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela Mensagem
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_RemetenteID')
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_RemetenteID] 
        FOREIGN KEY ([RemetenteID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_DestinatarioID')
    ALTER TABLE [Mensagem] ADD CONSTRAINT [FK_Mensagem_AspNetUsers_DestinatarioID] 
        FOREIGN KEY ([DestinatarioID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

-- Recriar Foreign Keys da tabela LogAcoes
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_LogAcoes_AspNetUsers_AuthID')
    ALTER TABLE [LogAcoes] ADD CONSTRAINT [FK_LogAcoes_AspNetUsers_AuthID] 
        FOREIGN KEY ([AuthID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE SET NULL;
GO

-- Recriar Foreign Keys das tabelas Comprador, Vendedor, Admin
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Comprador_AspNetUsers_CompradorID')
    ALTER TABLE [Comprador] ADD CONSTRAINT [FK_Comprador_AspNetUsers_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Vendedor_AspNetUsers_VendedorID')
    ALTER TABLE [Vendedor] ADD CONSTRAINT [FK_Vendedor_AspNetUsers_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Admin_AspNetUsers_AdminID')
    ALTER TABLE [Admin] ADD CONSTRAINT [FK_Admin_AspNetUsers_AdminID] 
        FOREIGN KEY ([AdminID]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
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
