using System;
using System.IO;
using System.Threading.Tasks;

using Microsoft.Data.Sqlite;

namespace PCCare.Data.Database
{
    /// <summary>
    /// Gestiona la ubicación, conexión e inicialización
    /// de la base de datos SQLite de PC Care Manager.
    /// </summary>
    public sealed class DatabaseManager
    {
        // Nombre del archivo SQLite.
        private const string DatabaseFileName = "PCCare.db";

        // Versión actual del esquema.
        private const int CurrentSchemaVersion = 2;

        // Ruta de la base de datos.
        public string DatabasePath { get; }

        // Cadena de conexión.
        public string ConnectionString { get; }

        /// <summary>
        /// Constructor del administrador de base de datos.
        /// </summary>
        public DatabaseManager()
        {
            // Carpeta LocalAppData del usuario actual.
            string localAppData =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData);

            // Carpeta de nuestra aplicación.
            string dataDirectory = Path.Combine(
                localAppData,
                "PCCareManager",
                "Data");

            // Creamos la carpeta si no existe.
            Directory.CreateDirectory(dataDirectory);

            // Ruta completa del archivo SQLite.
            DatabasePath = Path.Combine(
                dataDirectory,
                DatabaseFileName);

            // Construimos la conexión.
            SqliteConnectionStringBuilder builder = new()
            {
                DataSource = DatabasePath,

                Mode = SqliteOpenMode.ReadWriteCreate,

                ForeignKeys = true,

                Pooling = true
            };

            ConnectionString = builder.ToString();
        }

        /// <summary>
        /// Abre una nueva conexión SQLite.
        ///
        /// El llamador debe liberar la conexión
        /// cuando termine de utilizarla.
        /// </summary>
        public SqliteConnection OpenConnection()
        {
            SqliteConnection connection =
                new(ConnectionString);

            connection.Open();

            return connection;
        }

        /// <summary>
        /// Inicializa y actualiza el esquema SQLite.
        ///
        /// Ejecuta las migraciones pendientes en orden.
        /// Cada migración se ejecuta dentro de una transacción.
        /// </summary>
        public async Task InitializeAsync()
        {
            await using SqliteConnection connection =
                new(ConnectionString);

            await connection.OpenAsync();

            // Consultamos la versión actual.
            await using SqliteCommand versionCommand =
                connection.CreateCommand();

            versionCommand.CommandText =
                "PRAGMA user_version;";

            object? versionResult =
                await versionCommand.ExecuteScalarAsync();

            int version = Convert.ToInt32(versionResult);

            if (version > CurrentSchemaVersion)
            {
                throw new InvalidOperationException(
                    $"La base de datos utiliza el esquema {version}, " +
                    $"pero SysVitals Suite admite hasta la versión " +
                    $"{CurrentSchemaVersion}.");
            }

            // Ejecutamos únicamente las migraciones pendientes.
            while (version < CurrentSchemaVersion)
            {
                int nextVersion = version + 1;

                string resourceName = nextVersion switch
                {
                    1 => "PCCare.Data.Migrations.001_InitialSchema.sql",

                    2 => "PCCare.Data.Migrations.002_UsbDeviceRegistry.sql",

                    _ => throw new NotSupportedException(
                        $"No existe la migración {nextVersion}.")
                };

                string schema = LoadMigration(resourceName);

                // Cada migración tiene su propia transacción.
                await using SqliteTransaction transaction =
                    (SqliteTransaction)await connection.BeginTransactionAsync();

                try
                {
                    await using SqliteCommand command =
                        connection.CreateCommand();

                    command.Transaction = transaction;

                    command.CommandText = schema;

                    await command.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    version = nextVersion;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
        }

        /// <summary>
        /// Lee una migración SQL incorporada
        /// como recurso en PCCare.Data.
        /// </summary>
        private static string LoadMigration(string resourceName)
        {
            using Stream? stream =
                typeof(DatabaseManager).Assembly
                    .GetManifestResourceStream(resourceName);

            if (stream == null)
            {
                throw new FileNotFoundException(
                    $"No se encuentra el recurso SQL: {resourceName}");
            }

            using StreamReader reader = new(stream);

            return reader.ReadToEnd();
        }
    }
}