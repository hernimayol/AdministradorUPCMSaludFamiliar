/* ISSUNNE - cambio de contraseña obligatorio
   Version: 0.3 - requiere haber ejecutado 002_ISSUNNE_Identity.sql.
   - Agrega a dbo.Usuarios la marca DebeCambiarPassword. La API la activa al crear un usuario o
     restablecer su contraseña, y la quita cuando el usuario la cambia.
   - Los usuarios que ya existen quedan sin la marca: siguen entrando como hasta ahora.
   Se puede ejecutar más de una vez.
*/
USE ISSUNNE;
GO
IF COL_LENGTH('dbo.Usuarios','DebeCambiarPassword') IS NULL
    ALTER TABLE dbo.Usuarios ADD DebeCambiarPassword BIT NOT NULL CONSTRAINT DF_Usuarios_DebeCambiarPassword DEFAULT (0);
GO
PRINT 'Cambio de contraseña obligatorio de ISSUNNE configurado correctamente.';
GO
