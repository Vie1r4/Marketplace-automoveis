-- Script para alterar colunas de User IDs de INT para NVARCHAR(450)
-- Execute este script no SQL Server Management Studio
-- Este script remove temporariamente as foreign keys, altera os tipos, e depois recria as foreign keys

USE MarketplaceVeiculos;
GO

-- ===================================================================
-- PASSO 1: Remover todas as Foreign Keys que referenciam User IDs
-- ===================================================================

-- Remover Foreign Keys da tabela Conversa
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Comprador_CompradorID')
    ALTER TABLE [Conversa] DROP CONSTRAINT [FK_Conversa_Comprador_CompradorID];
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Vendedor_VendedorID')
    ALTER TABLE [Conversa] DROP CONSTRAINT [FK_Conversa_Vendedor_VendedorID];
GO

-- Remover Foreign Keys da tabela AvaliacaoVendedor
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Vendedor_VendedorID')
    ALTER TABLE [AvaliacaoVendedor] DROP CONSTRAINT [FK_AvaliacaoVendedor_Vendedor_VendedorID];
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Comprador_CompradorID')
    ALTER TABLE [AvaliacaoVendedor] DROP CONSTRAINT [FK_AvaliacaoVendedor_Comprador_CompradorID];
GO

-- Remover Foreign Keys da tabela Favorito
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Favorito_Comprador_CompradorID')
    ALTER TABLE [Favorito] DROP CONSTRAINT [FK_Favorito_Comprador_CompradorID];
GO

-- Remover Foreign Keys da tabela Proposta
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Proposta_Comprador_CompradorID')
    ALTER TABLE [Proposta] DROP CONSTRAINT [FK_Proposta_Comprador_CompradorID];
GO

-- Remover Foreign Keys da tabela Anuncio
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Anuncio_Vendedor_VendedorID')
    ALTER TABLE [Anuncio] DROP CONSTRAINT [FK_Anuncio_Vendedor_VendedorID];
GO

-- Remover Foreign Keys da tabela Mensagem
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_RemetenteID')
    ALTER TABLE [Mensagem] DROP CONSTRAINT [FK_Mensagem_AspNetUsers_RemetenteID];
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Mensagem_AspNetUsers_DestinatarioID')
    ALTER TABLE [Mensagem] DROP CONSTRAINT [FK_Mensagem_AspNetUsers_DestinatarioID];
GO

-- Remover Foreign Keys da tabela LogAcoes
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_LogAcoes_AspNetUsers_AuthID')
    ALTER TABLE [LogAcoes] DROP CONSTRAINT [FK_LogAcoes_AspNetUsers_AuthID];
GO

-- Remover Foreign Keys das tabelas Comprador, Vendedor, Admin (referenciam AspNetUsers)
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Comprador_AspNetUsers_CompradorID')
    ALTER TABLE [Comprador] DROP CONSTRAINT [FK_Comprador_AspNetUsers_CompradorID];
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Vendedor_AspNetUsers_VendedorID')
    ALTER TABLE [Vendedor] DROP CONSTRAINT [FK_Vendedor_AspNetUsers_VendedorID];
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Admin_AspNetUsers_AdminID')
    ALTER TABLE [Admin] DROP CONSTRAINT [FK_Admin_AspNetUsers_AdminID];
GO

-- Remover outras Foreign Keys que possam ter nomes diferentes (busca dinâmica)
DECLARE @sql NVARCHAR(MAX) = '';
SELECT @sql = @sql + 'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + '.' + QUOTENAME(OBJECT_NAME(parent_object_id)) 
    + ' DROP CONSTRAINT ' + QUOTENAME(name) + ';' + CHAR(13)
FROM sys.foreign_keys
WHERE (OBJECT_NAME(referenced_object_id) = 'Comprador' AND COL_NAME(referenced_object_id, constraint_column_id) = 'CompradorID')
   OR (OBJECT_NAME(referenced_object_id) = 'Vendedor' AND COL_NAME(referenced_object_id, constraint_column_id) = 'VendedorID')
   OR (OBJECT_NAME(referenced_object_id) = 'Admin' AND COL_NAME(referenced_object_id, constraint_column_id) = 'AdminID')
   OR (OBJECT_NAME(referenced_object_id) = 'AspNetUsers' AND (COL_NAME(referenced_object_id, constraint_column_id) = 'Id' OR COL_NAME(referenced_object_id, constraint_column_id) LIKE '%ID'));

IF LEN(@sql) > 0
    EXEC sp_executesql @sql;
GO

-- ===================================================================
-- PASSO 2: Alterar tipos de dados das colunas
-- ===================================================================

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
-- PASSO 3: Recriar Foreign Keys
-- ===================================================================

-- Recriar Foreign Keys da tabela Conversa
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Comprador_CompradorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Conversa_Vendedor_VendedorID')
    ALTER TABLE [Conversa] ADD CONSTRAINT [FK_Conversa_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE CASCADE;
GO

-- Recriar Foreign Keys da tabela AvaliacaoVendedor
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Vendedor_VendedorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE CASCADE;
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AvaliacaoVendedor_Comprador_CompradorID')
    ALTER TABLE [AvaliacaoVendedor] ADD CONSTRAINT [FK_AvaliacaoVendedor_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE CASCADE;
GO

-- Recriar Foreign Keys da tabela Favorito
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Favorito_Comprador_CompradorID')
    ALTER TABLE [Favorito] ADD CONSTRAINT [FK_Favorito_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE CASCADE;
GO

-- Recriar Foreign Keys da tabela Proposta
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Proposta_Comprador_CompradorID')
    ALTER TABLE [Proposta] ADD CONSTRAINT [FK_Proposta_Comprador_CompradorID] 
        FOREIGN KEY ([CompradorID]) REFERENCES [Comprador] ([CompradorID]) ON DELETE CASCADE;
GO

-- Recriar Foreign Keys da tabela Anuncio
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Anuncio_Vendedor_VendedorID')
    ALTER TABLE [Anuncio] ADD CONSTRAINT [FK_Anuncio_Vendedor_VendedorID] 
        FOREIGN KEY ([VendedorID]) REFERENCES [Vendedor] ([VendedorID]) ON DELETE CASCADE;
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

PRINT 'Script executado com sucesso! Todas as colunas de User IDs foram alteradas de INT para NVARCHAR(450).';
GO
