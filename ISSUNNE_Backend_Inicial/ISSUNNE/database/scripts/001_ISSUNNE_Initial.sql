/* ISSUNNE - esquema inicial SQL Server
   Version: 0.1 - estructura base, sin importar datos clínicos.
   Ejecutar en una base nueva llamada ISSUNNE.
*/
/* Necesarios para los índices filtrados. SSMS los activa por defecto; sqlcmd y otras herramientas no. */
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF DB_ID(N'ISSUNNE') IS NULL
    CREATE DATABASE ISSUNNE;
GO
USE ISSUNNE;
GO

/* Catálogos */
IF OBJECT_ID('dbo.Programas','U') IS NULL
CREATE TABLE dbo.Programas (
    ProgramaId SMALLINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Programas PRIMARY KEY,
    Codigo VARCHAR(20) NOT NULL CONSTRAINT UQ_Programas_Codigo UNIQUE,
    Nombre NVARCHAR(120) NOT NULL,
    Activo BIT NOT NULL CONSTRAINT DF_Programas_Activo DEFAULT (1)
);
GO
IF NOT EXISTS (SELECT 1 FROM dbo.Programas WHERE Codigo='SALUD_FAMILIAR')
    INSERT dbo.Programas(Codigo,Nombre) VALUES ('SALUD_FAMILIAR',N'Salud Familiar');
IF NOT EXISTS (SELECT 1 FROM dbo.Programas WHERE Codigo='UPCM')
    INSERT dbo.Programas(Codigo,Nombre) VALUES ('UPCM',N'Unidad de Prevención Cardiometabólica');
GO

/* Persona: una fila por DNI validado. DNI se conserva como texto para no perder formato. */
IF OBJECT_ID('dbo.Pacientes','U') IS NULL
CREATE TABLE dbo.Pacientes (
    PacienteId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pacientes PRIMARY KEY,
    DNI VARCHAR(20) NULL,
    DNIValidado BIT NOT NULL CONSTRAINT DF_Pacientes_DNIValidado DEFAULT (0),
    Nombre NVARCHAR(120) NOT NULL,
    Apellido NVARCHAR(120) NULL,
    FechaNacimiento DATE NULL,
    Sexo NVARCHAR(30) NULL,
    Telefono NVARCHAR(40) NULL,
    Email NVARCHAR(254) NULL,
    ObservacionesIdentidad NVARCHAR(1000) NULL,
    FechaAlta DATETIME2(0) NOT NULL CONSTRAINT DF_Pacientes_FechaAlta DEFAULT (SYSUTCDATETIME()),
    Activo BIT NOT NULL CONSTRAINT DF_Pacientes_Activo DEFAULT (1),
    CONSTRAINT CK_Pacientes_DNIValidado CHECK (DNIValidado=0 OR DNI IS NOT NULL)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_Pacientes_DNI_Validado' AND object_id=OBJECT_ID('dbo.Pacientes'))
    CREATE UNIQUE INDEX UX_Pacientes_DNI_Validado ON dbo.Pacientes(DNI)
        WHERE DNI IS NOT NULL AND DNIValidado=1;
GO

/* Pertenencia independiente a cada programa. */
IF OBJECT_ID('dbo.PacientePrograma','U') IS NULL
CREATE TABLE dbo.PacientePrograma (
    PacienteProgramaId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PacientePrograma PRIMARY KEY,
    PacienteId BIGINT NOT NULL,
    ProgramaId SMALLINT NOT NULL,
    FechaIngreso DATE NULL,
    FechaEgreso DATE NULL,
    Estado VARCHAR(20) NOT NULL CONSTRAINT DF_PacientePrograma_Estado DEFAULT ('ACTIVO'),
    CodigoOrigen NVARCHAR(100) NULL,
    Observaciones NVARCHAR(1000) NULL,
    CONSTRAINT FK_PacientePrograma_Paciente FOREIGN KEY(PacienteId) REFERENCES dbo.Pacientes(PacienteId),
    CONSTRAINT FK_PacientePrograma_Programa FOREIGN KEY(ProgramaId) REFERENCES dbo.Programas(ProgramaId),
    CONSTRAINT CK_PacientePrograma_Estado CHECK (Estado IN ('ACTIVO','INACTIVO','PENDIENTE')),
    CONSTRAINT CK_PacientePrograma_Fechas CHECK (FechaEgreso IS NULL OR FechaIngreso IS NULL OR FechaEgreso>=FechaIngreso)
);
GO
/* Con sedes (script 004), un paciente puede estar en el mismo programa en las dos: este índice ya no corresponde. */
IF COL_LENGTH('dbo.PacientePrograma','SedeId') IS NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_PacientePrograma_Paciente_Programa' AND object_id=OBJECT_ID('dbo.PacientePrograma'))
    CREATE UNIQUE INDEX UX_PacientePrograma_Paciente_Programa ON dbo.PacientePrograma(PacienteId,ProgramaId);
GO

/* Usuarios y auditoría. Autenticación se implementará en el backend con Identity. */
IF OBJECT_ID('dbo.Usuarios','U') IS NULL
CREATE TABLE dbo.Usuarios (
    UsuarioId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
    Nombre NVARCHAR(160) NOT NULL,
    Email NVARCHAR(254) NOT NULL CONSTRAINT UQ_Usuarios_Email UNIQUE,
    Activo BIT NOT NULL CONSTRAINT DF_Usuarios_Activo DEFAULT (1),
    FechaAlta DATETIME2(0) NOT NULL CONSTRAINT DF_Usuarios_FechaAlta DEFAULT (SYSUTCDATETIME())
);
GO
IF OBJECT_ID('dbo.Auditoria','U') IS NULL
CREATE TABLE dbo.Auditoria (
    AuditoriaId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Auditoria PRIMARY KEY,
    UsuarioId BIGINT NULL,
    Entidad NVARCHAR(100) NOT NULL,
    EntidadId NVARCHAR(80) NOT NULL,
    Accion VARCHAR(20) NOT NULL,
    Fecha DATETIME2(0) NOT NULL CONSTRAINT DF_Auditoria_Fecha DEFAULT (SYSUTCDATETIME()),
    Detalle NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Auditoria_Usuario FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(UsuarioId)
);
GO

/* Derivación entre programas: no copia ni mezcla historias clínicas. */
IF OBJECT_ID('dbo.DerivacionesEntreProgramas','U') IS NULL
CREATE TABLE dbo.DerivacionesEntreProgramas (
    DerivacionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DerivacionesEntreProgramas PRIMARY KEY,
    PacienteId BIGINT NOT NULL,
    ProgramaOrigenId SMALLINT NOT NULL,
    ProgramaDestinoId SMALLINT NOT NULL,
    FechaDerivacion DATE NULL,
    Motivo NVARCHAR(1000) NULL,
    Estado VARCHAR(20) NOT NULL CONSTRAINT DF_Derivacion_Estado DEFAULT ('PENDIENTE'),
    FechaAceptacion DATE NULL,
    Observaciones NVARCHAR(1000) NULL,
    CONSTRAINT FK_Derivacion_Paciente FOREIGN KEY(PacienteId) REFERENCES dbo.Pacientes(PacienteId),
    CONSTRAINT FK_Derivacion_Origen FOREIGN KEY(ProgramaOrigenId) REFERENCES dbo.Programas(ProgramaId),
    CONSTRAINT FK_Derivacion_Destino FOREIGN KEY(ProgramaDestinoId) REFERENCES dbo.Programas(ProgramaId),
    CONSTRAINT CK_Derivacion_Programas CHECK (ProgramaOrigenId<>ProgramaDestinoId),
    CONSTRAINT CK_Derivacion_Estado CHECK (Estado IN ('PENDIENTE','ACEPTADA','RECHAZADA','CANCELADA'))
);
GO

/* SALUD FAMILIAR */
IF OBJECT_ID('dbo.RegistroSaludFamiliar','U') IS NULL
CREATE TABLE dbo.RegistroSaludFamiliar (
    RegistroSFId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RegistroSaludFamiliar PRIMARY KEY,
    PacienteProgramaId BIGINT NOT NULL CONSTRAINT UQ_RegistroSF_PacientePrograma UNIQUE,
    NumeroPacienteOrigen NVARCHAR(100) NULL,
    FechaRegistro DATE NULL,
    FechaAsignacionEquipo DATE NULL,
    EdadAlRegistro SMALLINT NULL,
    TipoCircuito NVARCHAR(100) NULL,
    MedicoReferente NVARCHAR(160) NULL,
    LocalidadSector NVARCHAR(160) NULL,
    MotivoIncorporacion NVARCHAR(500) NULL,
    AntecedentesFactoresRiesgo NVARCHAR(MAX) NULL,
    EnfermedadCronica BIT NULL,
    CoordinacionInterdisciplinaria BIT NULL,
    FechaConsultaInicial DATE NULL,
    GrupoRiesgoInicial NVARCHAR(30) NULL,
    HistoriaClinicaDocumentada BIT NULL,
    VacunacionTamizajesAlDia BIT NULL,
    EvaluacionFamiliarSocial BIT NULL,
    FechaPlanCuidados DATE NULL,
    PlanCuidadosRegistrado BIT NULL,
    DerivacionesTexto NVARCHAR(MAX) NULL,
    Observaciones NVARCHAR(MAX) NULL,
    CONSTRAINT FK_RegistroSF_PacientePrograma FOREIGN KEY(PacienteProgramaId) REFERENCES dbo.PacientePrograma(PacienteProgramaId)
);
GO
IF OBJECT_ID('dbo.GastosSaludFamiliar','U') IS NULL
CREATE TABLE dbo.GastosSaludFamiliar (
    GastoId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GastosSF PRIMARY KEY,
    RegistroSFId BIGINT NOT NULL,
    Fecha DATE NULL,
    Categoria NVARCHAR(120) NOT NULL,
    Importe DECIMAL(18,2) NULL,
    Observaciones NVARCHAR(500) NULL,
    CONSTRAINT FK_GastosSF_Registro FOREIGN KEY(RegistroSFId) REFERENCES dbo.RegistroSaludFamiliar(RegistroSFId)
);
GO
IF OBJECT_ID('dbo.DerivacionesSaludFamiliar','U') IS NULL
CREATE TABLE dbo.DerivacionesSaludFamiliar (
    DerivacionSFId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DerivacionesSF PRIMARY KEY,
    RegistroSFId BIGINT NOT NULL,
    Servicio NVARCHAR(160) NOT NULL,
    Fecha DATE NULL,
    Estado NVARCHAR(60) NULL,
    Observaciones NVARCHAR(1000) NULL,
    CONSTRAINT FK_DerivacionesSF_Registro FOREIGN KEY(RegistroSFId) REFERENCES dbo.RegistroSaludFamiliar(RegistroSFId)
);
GO
IF OBJECT_ID('dbo.EvaluacionesSaludFamiliar','U') IS NULL
CREATE TABLE dbo.EvaluacionesSaludFamiliar (
    EvaluacionSFId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EvaluacionesSF PRIMARY KEY,
    RegistroSFId BIGINT NOT NULL,
    FechaEvaluacion DATE NULL,
    HistoriaClinicaDocumentada BIT NULL,
    VacunacionTamizajesAlDia BIT NULL,
    EvaluacionFamiliarSocialRealizada BIT NULL,
    PlanCuidadosRegistrado BIT NULL,
    Observaciones NVARCHAR(MAX) NULL,
    CONSTRAINT FK_EvaluacionesSF_Registro FOREIGN KEY(RegistroSFId) REFERENCES dbo.RegistroSaludFamiliar(RegistroSFId)
);
GO

/* UPCM: registro basal y atenciones/controles longitudinales separados. */
IF OBJECT_ID('dbo.RegistroUPCM','U') IS NULL
CREATE TABLE dbo.RegistroUPCM (
    RegistroUPCMId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RegistroUPCM PRIMARY KEY,
    PacienteProgramaId BIGINT NOT NULL CONSTRAINT UQ_RegistroUPCM_PacientePrograma UNIQUE,
    IdPacienteOrigen NVARCHAR(100) NULL,
    FechaIngreso DATE NULL,
    EdadAlIngreso SMALLINT NULL,
    ObraSocialSector NVARCHAR(160) NULL,
    MotivoIngreso NVARCHAR(500) NULL,
    DiagnosticosCVMetabolicos NVARCHAR(MAX) NULL,
    RiesgoCVInicial NVARCHAR(80) NULL,
    PesoInicialKg DECIMAL(7,2) NULL,
    TallaInicialM DECIMAL(4,2) NULL,
    CinturaInicialCm DECIMAL(7,2) NULL,
    PASInicial SMALLINT NULL,
    PADInicial SMALLINT NULL,
    HbA1cInicial DECIMAL(5,2) NULL,
    LDLInicial DECIMAL(7,2) NULL,
    TrigliceridosIniciales DECIMAL(7,2) NULL,
    Observaciones NVARCHAR(MAX) NULL,
    CONSTRAINT FK_RegistroUPCM_PacientePrograma FOREIGN KEY(PacienteProgramaId) REFERENCES dbo.PacientePrograma(PacienteProgramaId)
);
GO
IF OBJECT_ID('dbo.FactoresRiesgoUPCM','U') IS NULL
CREATE TABLE dbo.FactoresRiesgoUPCM (
    FactorRiesgoId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FactoresRiesgoUPCM PRIMARY KEY,
    RegistroUPCMId BIGINT NOT NULL,
    CodigoFactor VARCHAR(30) NOT NULL,
    Presente BIT NULL,
    Detalle NVARCHAR(500) NULL,
    CONSTRAINT FK_FactoresRiesgoUPCM_Registro FOREIGN KEY(RegistroUPCMId) REFERENCES dbo.RegistroUPCM(RegistroUPCMId),
    CONSTRAINT UQ_FactoresRiesgoUPCM UNIQUE(RegistroUPCMId,CodigoFactor)
);
GO
IF OBJECT_ID('dbo.AtencionesUPCM','U') IS NULL
CREATE TABLE dbo.AtencionesUPCM (
    AtencionUPCMId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AtencionesUPCM PRIMARY KEY,
    RegistroUPCMId BIGINT NOT NULL,
    NumeroAtencion SMALLINT NULL,
    CantidadAtencionesAcumuladas SMALLINT NULL,
    FechaAtencion DATE NULL,
    CircuitoCompleto NVARCHAR(80) NULL,
    DerivacionesOtorgadas NVARCHAR(500) NULL,
    RealizoCircuitoMismoDia NVARCHAR(100) NULL,
    AsistioNutricion NVARCHAR(80) NULL,
    AsistioPsicologia NVARCHAR(80) NULL,
    EstudiosSolicitados NVARCHAR(MAX) NULL,
    DebeVolver NVARCHAR(40) NULL,
    DebeColocarseMapa24hs NVARCHAR(40) NULL,
    EstudiosRealizados NVARCHAR(100) NULL,
    VolvioDespuesEstudios NVARCHAR(40) NULL,
    MotivoAusenciaCancelacion NVARCHAR(1000) NULL,
    CalculoRiesgoRealizado NVARCHAR(40) NULL,
    Observaciones NVARCHAR(MAX) NULL,
    FuenteHoja NVARCHAR(80) NULL,
    FilaOrigen INT NULL,
    CONSTRAINT FK_AtencionesUPCM_Registro FOREIGN KEY(RegistroUPCMId) REFERENCES dbo.RegistroUPCM(RegistroUPCMId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_AtencionesUPCM_Registro_Fecha' AND object_id=OBJECT_ID('dbo.AtencionesUPCM'))
    CREATE INDEX IX_AtencionesUPCM_Registro_Fecha ON dbo.AtencionesUPCM(RegistroUPCMId,FechaAtencion);
GO
IF OBJECT_ID('dbo.SeguimientosUPCM','U') IS NULL
CREATE TABLE dbo.SeguimientosUPCM (
    SeguimientoUPCMId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SeguimientosUPCM PRIMARY KEY,
    RegistroUPCMId BIGINT NOT NULL,
    NumeroControl SMALLINT NULL,
    FechaControl DATE NULL,
    PesoKg DECIMAL(7,2) NULL,
    CinturaCm DECIMAL(7,2) NULL,
    PAS SMALLINT NULL,
    PAD SMALLINT NULL,
    HbA1c DECIMAL(5,2) NULL,
    LDL DECIMAL(7,2) NULL,
    Trigliceridos DECIMAL(7,2) NULL,
    ActividadFisicaMinSemana SMALLINT NULL,
    AdherenciaPorcentaje DECIMAL(5,2) NULL,
    TabaquismoActual NVARCHAR(40) NULL,
    Hipoglucemias NVARCHAR(500) NULL,
    EventosCVInternaciones NVARCHAR(1000) NULL,
    Derivaciones NVARCHAR(MAX) NULL,
    EducacionRecibida NVARCHAR(500) NULL,
    ConductaAjustes NVARCHAR(MAX) NULL,
    ProximoControl DATE NULL,
    EstadoGlobal NVARCHAR(100) NULL,
    Observaciones NVARCHAR(MAX) NULL,
    FuenteHoja NVARCHAR(80) NULL,
    FilaOrigen INT NULL,
    CONSTRAINT FK_SeguimientosUPCM_Registro FOREIGN KEY(RegistroUPCMId) REFERENCES dbo.RegistroUPCM(RegistroUPCMId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_SeguimientosUPCM_Registro_Fecha' AND object_id=OBJECT_ID('dbo.SeguimientosUPCM'))
    CREATE INDEX IX_SeguimientosUPCM_Registro_Fecha ON dbo.SeguimientosUPCM(RegistroUPCMId,FechaControl);
GO

/* Importaciones: trazabilidad y staging para revisar antes de confirmar. */
IF OBJECT_ID('dbo.Importaciones','U') IS NULL
CREATE TABLE dbo.Importaciones (
    ImportacionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Importaciones PRIMARY KEY,
    NombreArchivo NVARCHAR(260) NOT NULL,
    Hoja NVARCHAR(120) NULL,
    ProgramaId SMALLINT NULL,
    FechaImportacion DATETIME2(0) NOT NULL CONSTRAINT DF_Importaciones_Fecha DEFAULT (SYSUTCDATETIME()),
    Estado VARCHAR(20) NOT NULL CONSTRAINT DF_Importaciones_Estado DEFAULT ('PENDIENTE'),
    TotalFilas INT NULL,
    FilasAceptadas INT NULL,
    FilasObservadas INT NULL,
    UsuarioId BIGINT NULL,
    Observaciones NVARCHAR(MAX) NULL,
    CONSTRAINT FK_Importaciones_Programa FOREIGN KEY(ProgramaId) REFERENCES dbo.Programas(ProgramaId),
    CONSTRAINT FK_Importaciones_Usuario FOREIGN KEY(UsuarioId) REFERENCES dbo.Usuarios(UsuarioId),
    CONSTRAINT CK_Importaciones_Estado CHECK (Estado IN ('PENDIENTE','VALIDADA','CONFIRMADA','CANCELADA','ERROR'))
);
GO
IF OBJECT_ID('dbo.FilasImportacion','U') IS NULL
CREATE TABLE dbo.FilasImportacion (
    FilaImportacionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FilasImportacion PRIMARY KEY,
    ImportacionId BIGINT NOT NULL,
    NumeroFilaOrigen INT NOT NULL,
    DNIOrigen NVARCHAR(40) NULL,
    IdentificadorOrigen NVARCHAR(100) NULL,
    DatosOriginales NVARCHAR(MAX) NOT NULL,
    EstadoValidacion VARCHAR(20) NOT NULL CONSTRAINT DF_FilasImportacion_Estado DEFAULT ('PENDIENTE'),
    MensajeValidacion NVARCHAR(2000) NULL,
    PacienteId BIGINT NULL,
    CONSTRAINT FK_FilasImportacion_Importacion FOREIGN KEY(ImportacionId) REFERENCES dbo.Importaciones(ImportacionId),
    CONSTRAINT FK_FilasImportacion_Paciente FOREIGN KEY(PacienteId) REFERENCES dbo.Pacientes(PacienteId),
    CONSTRAINT UQ_FilasImportacion_Origen UNIQUE(ImportacionId,NumeroFilaOrigen),
    CONSTRAINT CK_FilasImportacion_Estado CHECK (EstadoValidacion IN ('PENDIENTE','ACEPTADA','OBSERVADA','RECHAZADA'))
);
GO

PRINT 'Esquema inicial ISSUNNE creado correctamente.';
GO
