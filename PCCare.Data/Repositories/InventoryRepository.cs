using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

using Microsoft.Data.Sqlite;

using PCCare.Data.Database;
using PCCare.Data.Services;

using PCCare.Hardware.Models;

namespace PCCare.Data.Repositories
{
    /// <summary>
    /// Repositorio de inventarios de PC Care Manager.
    ///
    /// Gestiona el almacenamiento y consulta
    /// de inventarios históricos en SQLite.
    /// </summary>
    public sealed class InventoryRepository
    {
        private readonly DatabaseManager _database;

        public InventoryRepository(DatabaseManager database)
        {
            _database = database ??
                throw new ArgumentNullException(nameof(database));
        }

        // =====================================================
        // GUARDAR INVENTARIO
        // =====================================================

        /// <summary>
        /// Guarda un inventario completo en una transacción.
        ///
        /// Devuelve el identificador del inventario creado.
        /// </summary>
        public async Task<long> SaveAsync(
            HardwareInventory inventory)
        {
            ArgumentNullException.ThrowIfNull(inventory);

            string machineId =
                MachineIdentityService.GetMachineId();

            string nowUtc =
                DateTime.UtcNow.ToString(
                    "O",
                    CultureInfo.InvariantCulture);

            string scanDateUtc =
                inventory.ScanDate
                    .ToUniversalTime()
                    .ToString(
                        "O",
                        CultureInfo.InvariantCulture);

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteTransaction transaction =
                (SqliteTransaction)await connection.BeginTransactionAsync();

            try
            {
                // 1. Identificamos o creamos el ordenador.
                long computerId = await GetOrCreateComputerAsync(
                    connection,
                    transaction,
                    machineId,
                    inventory.ComputerName,
                    nowUtc);

                // 2. Creamos el registro del inventario.
                long inventoryId = await InsertInventoryAsync(
                    connection,
                    transaction,
                    computerId,
                    scanDateUtc,
                    inventory);

                // 3. Guardamos las categorías y componentes.
                foreach (var category in GetCategories(inventory))
                {
                    foreach (InventoryComponent component
                             in category.Components)
                    {
                        long componentId =
                            await InsertComponentAsync(
                                connection,
                                transaction,
                                inventoryId,
                                category.Name,
                                component);

                        // 4. Guardamos sus propiedades.
                        foreach (InventoryItem property
                                 in component.Properties)
                        {
                            await InsertPropertyAsync(
                                connection,
                                transaction,
                                componentId,
                                property);
                        }
                    }
                }

                // 5. Confirmamos todas las operaciones.
                await transaction.CommitAsync();

                return inventoryId;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // =====================================================
        // ORDENADOR
        // =====================================================

        private static async Task<long> GetOrCreateComputerAsync(
            SqliteConnection connection,
            SqliteTransaction transaction,
            string machineId,
            string computerName,
            string nowUtc)
        {
            await using SqliteCommand insert =
                connection.CreateCommand();

            insert.Transaction = transaction;

            insert.CommandText =
                """
                INSERT INTO Computers
                (
                    MachineId,
                    ComputerName,
                    FirstSeenUtc,
                    LastSeenUtc
                )
                VALUES
                (
                    $machineId,
                    $computerName,
                    $nowUtc,
                    $nowUtc
                )
                ON CONFLICT(MachineId)
                DO UPDATE SET
                    ComputerName = excluded.ComputerName,
                    LastSeenUtc = excluded.LastSeenUtc;
                """;

            insert.Parameters.AddWithValue(
                "$machineId", machineId);

            insert.Parameters.AddWithValue(
                "$computerName", computerName);

            insert.Parameters.AddWithValue(
                "$nowUtc", nowUtc);

            await insert.ExecuteNonQueryAsync();

            await using SqliteCommand select =
                connection.CreateCommand();

            select.Transaction = transaction;

            select.CommandText =
                """
                SELECT ComputerId
                FROM Computers
                WHERE MachineId = $machineId;
                """;

            select.Parameters.AddWithValue(
                "$machineId", machineId);

            object? result =
                await select.ExecuteScalarAsync();

            return Convert.ToInt64(result);
        }

        // =====================================================
        // INVENTARIO
        // =====================================================

        private static async Task<long> InsertInventoryAsync(
            SqliteConnection connection,
            SqliteTransaction transaction,
            long computerId,
            string scanDateUtc,
            HardwareInventory inventory)
        {
            int componentCount = 0;

            foreach (var category in GetCategories(inventory))
            {
                componentCount += category.Components.Count;
            }

            await using SqliteCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText =
                """
                INSERT INTO Inventories
                (
                    ComputerId,
                    ScanDateUtc,
                    Status,
                    ComponentCount,
                    ErrorCount
                )
                VALUES
                (
                    $computerId,
                    $scanDateUtc,
                    $status,
                    $componentCount,
                    $errorCount
                );

                SELECT last_insert_rowid();
                """;

            command.Parameters.AddWithValue(
                "$computerId", computerId);

            command.Parameters.AddWithValue(
                "$scanDateUtc", scanDateUtc);

            command.Parameters.AddWithValue(
                "$status",
                inventory.Errors.Count == 0
                    ? "Completed"
                    : "Partial");

            command.Parameters.AddWithValue(
                "$componentCount", componentCount);

            command.Parameters.AddWithValue(
                "$errorCount", inventory.Errors.Count);

            object? result =
                await command.ExecuteScalarAsync();

            return Convert.ToInt64(result);
        }

        // =====================================================
        // COMPONENTES
        // =====================================================

        private static async Task<long> InsertComponentAsync(
            SqliteConnection connection,
            SqliteTransaction transaction,
            long inventoryId,
            string category,
            InventoryComponent component)
        {
            // En esta primera versión no inventamos
            // identificadores de hardware que aún
            // no tenemos correctamente normalizados.

            await using SqliteCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText =
                """
                INSERT INTO Components
                (
                    InventoryId,
                    Category,
                    ComponentName,
                    HardwareId,
                    ComponentKey
                )
                VALUES
                (
                    $inventoryId,
                    $category,
                    $componentName,
                    $hardwareId,
                    $componentKey
                );

                SELECT last_insert_rowid();
                """;

            command.Parameters.AddWithValue(
                "$inventoryId", inventoryId);

            command.Parameters.AddWithValue(
                "$category", category);

            command.Parameters.AddWithValue(
                "$componentName", component.Name);

            command.Parameters.AddWithValue(
                "$hardwareId", DBNull.Value);

            command.Parameters.AddWithValue(
                "$componentKey", DBNull.Value);

            object? result =
                await command.ExecuteScalarAsync();

            return Convert.ToInt64(result);
        }

        // =====================================================
        // PROPIEDADES
        // =====================================================

        private static async Task InsertPropertyAsync(
            SqliteConnection connection,
            SqliteTransaction transaction,
            long componentId,
            InventoryItem property)
        {
            await using SqliteCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText =
                """
                INSERT INTO ComponentProperties
                (
                    ComponentId,
                    PropertyName,
                    PropertyValue,
                    RawValue,
                    ValueType
                )
                VALUES
                (
                    $componentId,
                    $propertyName,
                    $propertyValue,
                    $rawValue,
                    $valueType
                );
                """;

            command.Parameters.AddWithValue(
                "$componentId", componentId);

            command.Parameters.AddWithValue(
                "$propertyName", property.Name);

            command.Parameters.AddWithValue(
                "$propertyValue", property.Value);

            // Todavía no conservamos los valores WMI
            // originales en nuestro modelo.
            command.Parameters.AddWithValue(
                "$rawValue", DBNull.Value);

            command.Parameters.AddWithValue(
                "$valueType", DBNull.Value);

            await command.ExecuteNonQueryAsync();
        }

        // =====================================================
        // CONSULTAR INVENTARIOS HISTÓRICOS
        // =====================================================

        /// <summary>
        /// Obtiene los inventarios guardados para
        /// la instalación local de PC Care Manager.
        /// </summary>
        public async Task<List<InventoryRecord>> GetInventoriesAsync()
        {
            List<InventoryRecord> inventories = new();

            string machineId =
                MachineIdentityService.GetMachineId();

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteCommand command =
                connection.CreateCommand();

            command.CommandText =
                """
                SELECT
                    i.InventoryId,
                    i.ScanDateUtc,
                    i.Status,
                    i.ComponentCount,
                    i.ErrorCount
                FROM Inventories i
                INNER JOIN Computers c
                    ON c.ComputerId = i.ComputerId
                WHERE c.MachineId = $machineId
                ORDER BY i.ScanDateUtc DESC, i.InventoryId DESC;
                """;

            command.Parameters.AddWithValue(
                "$machineId", machineId);

            await using SqliteDataReader reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                inventories.Add(new InventoryRecord
                {
                    InventoryId = reader.GetInt64(0),

                    ScanDateUtc = DateTime.Parse(
                        reader.GetString(1),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind),

                    Status = reader.GetString(2),

                    ComponentCount = reader.GetInt32(3),

                    ErrorCount = reader.GetInt32(4)
                });
            }

            return inventories;
        }

        /// <summary>
        /// Recupera un inventario histórico completo.
        ///
        /// Incluye los componentes y sus propiedades.
        /// Solo permite recuperar inventarios pertenecientes
        /// a la instalación local de PC Care Manager.
        /// </summary>
        public async Task<HardwareInventory?> GetInventoryAsync(long inventoryId)
        {
            if (inventoryId <= 0)
                return null;

            string machineId = MachineIdentityService.GetMachineId();

            await using SqliteConnection connection =
                _database.OpenConnection();

            // Primero comprobamos que el inventario existe
            // y pertenece al equipo actual.
            await using SqliteCommand headerCommand =
                connection.CreateCommand();

            headerCommand.CommandText =
                """
        SELECT
            i.ScanDateUtc,
            c.ComputerName
        FROM Inventories i
        INNER JOIN Computers c
            ON c.ComputerId = i.ComputerId
        WHERE i.InventoryId = $inventoryId
          AND c.MachineId = $machineId;
        """;

            headerCommand.Parameters.AddWithValue(
                "$inventoryId", inventoryId);

            headerCommand.Parameters.AddWithValue(
                "$machineId", machineId);

            HardwareInventory inventory;

            await using (SqliteDataReader reader =
                await headerCommand.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync())
                    return null;

                inventory = new HardwareInventory
                {
                    ScanDate = DateTime.Parse(
                        reader.GetString(0),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind),

                    ComputerName = reader.GetString(1)
                };
            }

            // Recuperamos los componentes.
            await using SqliteCommand componentsCommand =
                connection.CreateCommand();

            componentsCommand.CommandText =
                """
        SELECT
            ComponentId,
            Category,
            ComponentName
        FROM Components
        WHERE InventoryId = $inventoryId
        ORDER BY Category, ComponentId;
        """;

            componentsCommand.Parameters.AddWithValue(
                "$inventoryId", inventoryId);

            var components = new List<(
                long Id,
                string Category,
                InventoryComponent Component)>();

            await using (SqliteDataReader reader =
                await componentsCommand.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    components.Add((
                        reader.GetInt64(0),
                        reader.GetString(1),
                        new InventoryComponent
                        {
                            Name = reader.GetString(2)
                        }
                    ));
                }
            }

            // Recuperamos todas las propiedades mediante
            // una única consulta para evitar una consulta
            // independiente por cada dispositivo.
            await using SqliteCommand propertiesCommand =
                connection.CreateCommand();

            propertiesCommand.CommandText =
                """
        SELECT
            p.ComponentId,
            p.PropertyName,
            p.PropertyValue
        FROM ComponentProperties p
        INNER JOIN Components c
            ON c.ComponentId = p.ComponentId
        WHERE c.InventoryId = $inventoryId
        ORDER BY p.PropertyId;
        """;

            propertiesCommand.Parameters.AddWithValue(
                "$inventoryId", inventoryId);

            var propertiesByComponent =
                new Dictionary<long, List<InventoryItem>>();

            await using (SqliteDataReader reader =
                await propertiesCommand.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    long componentId = reader.GetInt64(0);

                    if (!propertiesByComponent.TryGetValue(
                        componentId,
                        out List<InventoryItem>? properties))
                    {
                        properties = new List<InventoryItem>();

                        propertiesByComponent[componentId] = properties;
                    }

                    properties.Add(new InventoryItem
                    {
                        Name = reader.GetString(1),

                        Value = reader.IsDBNull(2)
                            ? "No disponible"
                            : reader.GetString(2)
                    });
                }
            }

            // Reconstruimos el inventario original.
            foreach (var entry in components)
            {
                if (propertiesByComponent.TryGetValue(
                    entry.Id,
                    out List<InventoryItem>? properties))
                {
                    entry.Component.Properties = properties;
                }

                switch (entry.Category)
                {
                    case "Sistema operativo":
                        inventory.OperatingSystem.Add(entry.Component);
                        break;

                    case "Procesadores":
                        inventory.Processors.Add(entry.Component);
                        break;

                    case "Placa base":
                        inventory.Motherboards.Add(entry.Component);
                        break;

                    case "BIOS / UEFI":
                        inventory.Bios.Add(entry.Component);
                        break;

                    case "Memoria RAM":
                        inventory.MemoryModules.Add(entry.Component);
                        break;

                    case "Tarjetas gráficas":
                        inventory.GraphicsCards.Add(entry.Component);
                        break;

                    case "Discos":
                        inventory.Disks.Add(entry.Component);
                        break;

                    case "Adaptadores de red":
                        inventory.NetworkAdapters.Add(entry.Component);
                        break;

                    case "Controladores":
                        inventory.Drivers.Add(entry.Component);
                        break;
                }
            }

            return inventory;
        }

        // =====================================================
        // CATEGORÍAS
        // =====================================================

        private static IEnumerable<(
            string Name,
            List<InventoryComponent> Components)> GetCategories(
                HardwareInventory inventory)
        {
            yield return ("Sistema operativo", inventory.OperatingSystem);
            yield return ("Procesadores", inventory.Processors);
            yield return ("Placa base", inventory.Motherboards);
            yield return ("BIOS / UEFI", inventory.Bios);
            yield return ("Memoria RAM", inventory.MemoryModules);
            yield return ("Tarjetas gráficas", inventory.GraphicsCards);
            yield return ("Discos", inventory.Disks);
            yield return ("Adaptadores de red", inventory.NetworkAdapters);
            yield return ("Controladores", inventory.Drivers);
        }
    }

    /// <summary>
    /// Resumen de un inventario almacenado.
    /// </summary>
    public sealed class InventoryRecord
    {
        public long InventoryId { get; set; }

        public DateTime ScanDateUtc { get; set; }

        public string Status { get; set; } = string.Empty;

        public int ComponentCount { get; set; }

        public int ErrorCount { get; set; }
    }
}