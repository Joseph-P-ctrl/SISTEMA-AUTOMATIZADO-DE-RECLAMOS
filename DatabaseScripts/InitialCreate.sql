IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [HistoricosConsumo] (
    [Id] int NOT NULL IDENTITY,
    [NumeroSuministro] nvarchar(30) NOT NULL,
    [Periodo] datetime2 NOT NULL,
    [ConsumoKwh] decimal(18,2) NOT NULL,
    [LecturaInicial] decimal(18,2) NOT NULL,
    [LecturaFinal] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_HistoricosConsumo] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Reclamos] (
    [Id] int NOT NULL IDENTITY,
    [NumeroSuministro] nvarchar(30) NOT NULL,
    [ClienteNombre] nvarchar(150) NOT NULL,
    [FechaRegistro] datetime2 NOT NULL,
    [PeriodoReclamado] datetime2 NOT NULL,
    [ConsumoPeriodoReclamado] decimal(18,2) NOT NULL,
    [Motivo] nvarchar(300) NULL,
    [ClasificacionAutomatica] int NULL,
    CONSTRAINT [PK_Reclamos] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [EvaluacionesReclamo] (
    [Id] int NOT NULL IDENTITY,
    [ReclamoId] int NOT NULL,
    [FechaEvaluacion] datetime2 NOT NULL,
    [PromedioUltimos12Periodos] decimal(18,2) NOT NULL,
    [ConsumoPeriodoReclamado] decimal(18,2) NOT NULL,
    [VariacionPorcentual] decimal(9,2) NOT NULL,
    [TieneLecturasCero] bit NOT NULL,
    [Resultado] int NOT NULL,
    [Observaciones] nvarchar(500) NOT NULL,
    CONSTRAINT [PK_EvaluacionesReclamo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EvaluacionesReclamo_Reclamos_ReclamoId] FOREIGN KEY ([ReclamoId]) REFERENCES [Reclamos] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [OrdenesTrabajo] (
    [Id] int NOT NULL IDENTITY,
    [ReclamoId] int NOT NULL,
    [NumeroOrden] nvarchar(30) NOT NULL,
    [FechaGeneracion] datetime2 NOT NULL,
    [TipoTrabajo] nvarchar(100) NOT NULL,
    [Estado] nvarchar(50) NOT NULL,
    CONSTRAINT [PK_OrdenesTrabajo] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrdenesTrabajo_Reclamos_ReclamoId] FOREIGN KEY ([ReclamoId]) REFERENCES [Reclamos] ([Id]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_EvaluacionesReclamo_ReclamoId] ON [EvaluacionesReclamo] ([ReclamoId]);
GO

CREATE INDEX [IX_HistoricosConsumo_NumeroSuministro_Periodo] ON [HistoricosConsumo] ([NumeroSuministro], [Periodo]);
GO

CREATE INDEX [IX_OrdenesTrabajo_ReclamoId] ON [OrdenesTrabajo] ([ReclamoId]);
GO

CREATE INDEX [IX_Reclamos_NumeroSuministro] ON [Reclamos] ([NumeroSuministro]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260303202035_InitialCreate', N'8.0.24');
GO

COMMIT;
GO

