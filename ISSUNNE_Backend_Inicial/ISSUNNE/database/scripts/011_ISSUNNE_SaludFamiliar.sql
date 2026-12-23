/* ISSUNNE - atenciones y familiares en Salud Familiar
   Version: 0.11 - requiere haber ejecutado 010_ISSUNNE_Gastos.sql.
   - AtencionesSF: cada consulta del paciente, o el turno que canceló (con el motivo). Se cargan solo desde la ficha.
   - RegistroSaludFamiliar.PoseeFamiliaresAfiliados: si tiene familiares que también son afiliados de ISSUNNE.
   - FamiliaresSF: el nombre completo y el DNI de cada uno.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.AtencionesSF','U') IS NULL
CREATE TABLE dbo.AtencionesSF (
    AtencionSFId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AtencionesSF PRIMARY KEY,
    RegistroSFId BIGINT NOT NULL CONSTRAINT FK_AtencionesSF_Registro FOREIGN KEY REFERENCES dbo.RegistroSaludFamiliar(RegistroSFId),
    FechaAtencion DATE NOT NULL,
    TurnoCancelado BIT NOT NULL CONSTRAINT DF_AtencionesSF_Cancelado DEFAULT (0),
    MotivoConsulta NVARCHAR(500) NULL,
    MedicoAtendio NVARCHAR(160) NULL,
    PesoKg DECIMAL(7,2) NULL,
    PAS SMALLINT NULL,
    PAD SMALLINT NULL,
    Derivaciones NVARCHAR(500) NULL,
    DebeVolver NVARCHAR(40) NULL,
    MotivoAusenciaCancelacion NVARCHAR(1000) NULL,
    Observaciones NVARCHAR(MAX) NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UQ_AtencionesSF_Registro_Fecha' AND object_id=OBJECT_ID('dbo.AtencionesSF'))
    -- Una por día: si dos personas cargan la misma al mismo tiempo, la segunda recibe un aviso.
    CREATE UNIQUE INDEX UQ_AtencionesSF_Registro_Fecha ON dbo.AtencionesSF(RegistroSFId,FechaAtencion);
GO
IF COL_LENGTH('dbo.RegistroSaludFamiliar','PoseeFamiliaresAfiliados') IS NULL
    ALTER TABLE dbo.RegistroSaludFamiliar ADD PoseeFamiliaresAfiliados BIT NULL;
GO
IF OBJECT_ID('dbo.FamiliaresSF','U') IS NULL
CREATE TABLE dbo.FamiliaresSF (
    FamiliarId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FamiliaresSF PRIMARY KEY,
    RegistroSFId BIGINT NOT NULL CONSTRAINT FK_FamiliaresSF_Registro FOREIGN KEY REFERENCES dbo.RegistroSaludFamiliar(RegistroSFId),
    NombreCompleto NVARCHAR(200) NOT NULL,
    DNI VARCHAR(8) NOT NULL,
    CONSTRAINT UQ_FamiliaresSF_DNI UNIQUE(RegistroSFId,DNI)
);
GO

PRINT 'Atenciones y familiares de Salud Familiar en ISSUNNE preparados correctamente.';
GO
