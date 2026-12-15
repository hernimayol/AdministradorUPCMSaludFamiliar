/* ISSUNNE - sedes Corrientes y Chaco
   Version: 0.4 - requiere haber ejecutado 003_ISSUNNE_CambioPassword.sql.
   - Crea dbo.Sedes y los roles CORRIENTES y CHACO.
   - Agrega la sede a dbo.PacientePrograma: un paciente puede estar en los dos programas y en las dos sedes,
     y cada sede ve solo lo suyo. La persona (dbo.Pacientes) sigue siendo una sola.
   - Los vínculos que ya existían quedan en Corrientes.
   - Los roles SALUD_FAMILIAR y UPCM no se borran, pero la API ya no los usa.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.Sedes','U') IS NULL
CREATE TABLE dbo.Sedes (
    SedeId SMALLINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sedes PRIMARY KEY,
    Codigo VARCHAR(20) NOT NULL CONSTRAINT UQ_Sedes_Codigo UNIQUE,
    Nombre NVARCHAR(120) NOT NULL,
    Activo BIT NOT NULL CONSTRAINT DF_Sedes_Activo DEFAULT (1)
);
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Sedes WHERE Codigo='CORRIENTES')
    INSERT dbo.Sedes(Codigo,Nombre) VALUES ('CORRIENTES',N'Corrientes');
IF NOT EXISTS (SELECT 1 FROM dbo.Sedes WHERE Codigo='CHACO')
    INSERT dbo.Sedes(Codigo,Nombre) VALUES ('CHACO',N'Chaco');
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NormalizedName='CORRIENTES')
    INSERT dbo.Roles(Name,NormalizedName,ConcurrencyStamp) VALUES ('CORRIENTES','CORRIENTES',CONVERT(NVARCHAR(36),NEWID()));
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE NormalizedName='CHACO')
    INSERT dbo.Roles(Name,NormalizedName,ConcurrencyStamp) VALUES ('CHACO','CHACO',CONVERT(NVARCHAR(36),NEWID()));
GO

/* Sede de cada vínculo: primero se completa y después se hace obligatoria. */
IF COL_LENGTH('dbo.PacientePrograma','SedeId') IS NULL
    ALTER TABLE dbo.PacientePrograma ADD SedeId SMALLINT NULL
        CONSTRAINT FK_PacientePrograma_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId);
GO
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.PacientePrograma') AND name='SedeId' AND is_nullable=1)
BEGIN
    UPDATE dbo.PacientePrograma SET SedeId=(SELECT SedeId FROM dbo.Sedes WHERE Codigo='CORRIENTES') WHERE SedeId IS NULL;
    ALTER TABLE dbo.PacientePrograma ALTER COLUMN SedeId SMALLINT NOT NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_PacientePrograma_Paciente_Programa_Sede' AND object_id=OBJECT_ID('dbo.PacientePrograma'))
    CREATE UNIQUE INDEX UX_PacientePrograma_Paciente_Programa_Sede ON dbo.PacientePrograma(PacienteId,ProgramaId,SedeId);
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_PacientePrograma_Paciente_Programa' AND object_id=OBJECT_ID('dbo.PacientePrograma'))
    DROP INDEX UX_PacientePrograma_Paciente_Programa ON dbo.PacientePrograma;
GO

PRINT 'Sedes de ISSUNNE creadas correctamente.';
GO
