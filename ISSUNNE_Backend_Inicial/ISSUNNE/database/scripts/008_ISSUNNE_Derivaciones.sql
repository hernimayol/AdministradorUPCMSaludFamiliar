/* ISSUNNE - derivaciones
   Version: 0.8 - requiere haber ejecutado 007_ISSUNNE_Metas.sql.
   - Derivaciones: a qué profesional o programa se derivó a un paciente, para qué día, y si asistió.
   Pertenecen al programa y la sede que derivan. No reemplazan los textos de derivaciones de las planillas.
   Las tablas DerivacionesEntreProgramas y DerivacionesSaludFamiliar, del script 001, siguen sin uso.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.Derivaciones','U') IS NULL
CREATE TABLE dbo.Derivaciones (
    DerivacionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Derivaciones PRIMARY KEY,
    PacienteProgramaId BIGINT NOT NULL CONSTRAINT FK_Derivaciones_PacientePrograma FOREIGN KEY REFERENCES dbo.PacientePrograma(PacienteProgramaId),
    Profesion NVARCHAR(100) NOT NULL,
    FechaTurno DATE NOT NULL,
    Asistio BIT NULL, -- NULL: todavía no se sabe
    CONSTRAINT UQ_Derivaciones_Turno UNIQUE(PacienteProgramaId,Profesion,FechaTurno)
);
GO

PRINT 'Derivaciones de ISSUNNE preparadas correctamente.';
GO
