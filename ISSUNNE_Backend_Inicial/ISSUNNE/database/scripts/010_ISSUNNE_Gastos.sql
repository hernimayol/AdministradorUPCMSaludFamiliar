/* ISSUNNE - gastos en los dos programas
   Version: 0.10 - requiere haber ejecutado 009_ISSUNNE_Auditoria.sql.
   - TiposGasto: los estudios y las atenciones con profesionales que se pagan, por sede y programa.
     Los administradores agregan tipos nuevos o dejan de usar alguno desde el sistema. No se borran:
     los gastos cargados los siguen usando.
   - GastosUPCM: los gastos de UPCM, igual que GastosSaludFamiliar.
   Los gastos guardan el código del tipo (Categoria). Los de Salud Familiar que ya estaban no cambian.
   Se puede ejecutar más de una vez.
*/
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
USE ISSUNNE;
GO
IF OBJECT_ID('dbo.TiposGasto','U') IS NULL
CREATE TABLE dbo.TiposGasto (
    TipoGastoId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposGasto PRIMARY KEY,
    SedeId SMALLINT NOT NULL CONSTRAINT FK_TiposGasto_Sede FOREIGN KEY REFERENCES dbo.Sedes(SedeId),
    ProgramaId SMALLINT NOT NULL CONSTRAINT FK_TiposGasto_Programa FOREIGN KEY REFERENCES dbo.Programas(ProgramaId),
    Codigo NVARCHAR(120) NOT NULL,
    Nombre NVARCHAR(100) NOT NULL,
    Clase VARCHAR(10) NOT NULL CONSTRAINT CK_TiposGasto_Clase CHECK (Clase IN ('ESTUDIO','ATENCION')),
    Activo BIT NOT NULL CONSTRAINT DF_TiposGasto_Activo DEFAULT (1),
    Orden INT NOT NULL CONSTRAINT DF_TiposGasto_Orden DEFAULT (0),
    CONSTRAINT UQ_TiposGasto_Codigo UNIQUE(SedeId,ProgramaId,Codigo)
);
GO
INSERT dbo.TiposGasto(SedeId,ProgramaId,Codigo,Nombre,Clase,Orden)
SELECT s.SedeId, p.ProgramaId, t.Codigo, t.Nombre, t.Clase, t.Orden
FROM dbo.Sedes s
CROSS JOIN (VALUES
    -- Salud Familiar: los códigos de los estudios son los de las columnas de la planilla.
    ('SALUD_FAMILIAR','LABORATORIO',N'Laboratorio','ESTUDIO',1),
    ('SALUD_FAMILIAR','ELECTROCARDIOGRAMA',N'Electrocardiograma','ESTUDIO',2),
    ('SALUD_FAMILIAR','MAMOGRAFIA',N'Mamografía','ESTUDIO',3),
    ('SALUD_FAMILIAR','ECO_DOPPLER',N'Eco doppler','ESTUDIO',4),
    ('SALUD_FAMILIAR','RADIOGRAFIAS',N'Radiografías','ESTUDIO',5),
    ('SALUD_FAMILIAR','OTROS',N'Otros estudios','ESTUDIO',6),
    ('SALUD_FAMILIAR','MEDICINA_FAMILIAR',N'Medicina familiar','ATENCION',11),
    ('SALUD_FAMILIAR','NUTRICION',N'Nutrición','ATENCION',12),
    ('SALUD_FAMILIAR','PSICOLOGIA',N'Psicología','ATENCION',13),
    ('SALUD_FAMILIAR','OFTALMOLOGIA',N'Oftalmología','ATENCION',14),
    ('SALUD_FAMILIAR','OTORRINOLARINGOLOGIA',N'Otorrinolaringología','ATENCION',15),
    ('SALUD_FAMILIAR','ODONTOLOGIA',N'Odontología','ATENCION',16),
    ('UPCM','LABORATORIO',N'Laboratorio','ESTUDIO',1),
    ('UPCM','ECO_DOPPLER_COLOR',N'Eco doppler color','ESTUDIO',2),
    ('UPCM','ECO_DOPPLER_VASCULAR',N'Eco doppler vascular','ESTUDIO',3),
    ('UPCM','MAPA_24_HS',N'MAPA 24 hs','ESTUDIO',4),
    ('UPCM','FONDO_DE_OJO',N'Fondo de ojo','ESTUDIO',5),
    ('UPCM','ELECTROCARDIOGRAMA',N'Electrocardiograma','ESTUDIO',6),
    ('UPCM','CARDIOLOGIA',N'Cardiología','ATENCION',11),
    ('UPCM','ASISTENTE_SOCIAL',N'Asistente social','ATENCION',12),
    ('UPCM','ENFERMERIA',N'Enfermería','ATENCION',13),
    ('UPCM','NUTRICION',N'Nutrición','ATENCION',14),
    ('UPCM','OFTALMOLOGIA',N'Oftalmología','ATENCION',15),
    ('UPCM','PSICOLOGIA',N'Psicología','ATENCION',16)
) t(Programa,Codigo,Nombre,Clase,Orden)
JOIN dbo.Programas p ON p.Codigo = t.Programa
WHERE NOT EXISTS (SELECT 1 FROM dbo.TiposGasto x WHERE x.SedeId=s.SedeId AND x.ProgramaId=p.ProgramaId AND x.Codigo=t.Codigo);
GO
IF OBJECT_ID('dbo.GastosUPCM','U') IS NULL
CREATE TABLE dbo.GastosUPCM (
    GastoId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GastosUPCM PRIMARY KEY,
    RegistroUPCMId BIGINT NOT NULL CONSTRAINT FK_GastosUPCM_Registro FOREIGN KEY REFERENCES dbo.RegistroUPCM(RegistroUPCMId),
    Fecha DATE NULL,
    Categoria NVARCHAR(120) NOT NULL,
    Importe DECIMAL(18,2) NULL,
    Observaciones NVARCHAR(500) NULL
);
GO

PRINT 'Gastos de ISSUNNE preparados correctamente.';
GO
