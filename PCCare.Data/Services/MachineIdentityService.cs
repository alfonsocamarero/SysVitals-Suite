using System;
using System.IO;

namespace PCCare.Data.Services
{
    /// <summary>
    /// Gestiona un identificador persistente del equipo
    /// para la instalación actual de PC Care Manager.
    /// </summary>
    public static class MachineIdentityService
    {
        private static readonly string IdentityPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "PCCareManager",
                "machine.id");

        /// <summary>
        /// Obtiene el identificador del equipo.
        ///
        /// Si todavía no existe, genera uno nuevo.
        /// </summary>
        public static string GetMachineId()
        {
            string directory =
                Path.GetDirectoryName(IdentityPath)!;

            Directory.CreateDirectory(directory);

            if (File.Exists(IdentityPath))
            {
                string existingId =
                    File.ReadAllText(IdentityPath).Trim();

                if (Guid.TryParse(existingId, out Guid parsedId))
                {
                    return parsedId.ToString("D");
                }

                throw new InvalidDataException(
                    "El identificador del equipo no es válido.");
            }

            string machineId =
                Guid.NewGuid().ToString("D");

            // CreateNew evita sobrescribir un identificador
            // creado previamente por otra ejecución.
            try
            {
                using FileStream stream = new(
                    IdentityPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);

                using StreamWriter writer = new(stream);

                writer.Write(machineId);
            }
            catch (IOException) when (File.Exists(IdentityPath))
            {
                // Otra ejecución pudo crear el archivo.
                // Recuperamos el identificador existente.
                string existingId =
                    File.ReadAllText(IdentityPath).Trim();

                if (Guid.TryParse(existingId, out Guid parsedId))
                {
                    return parsedId.ToString("D");
                }

                throw;
            }

            return machineId;
        }
    }
}