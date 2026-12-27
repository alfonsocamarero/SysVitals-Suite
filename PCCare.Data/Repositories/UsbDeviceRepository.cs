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
    /// Mantiene el registro histórico de dispositivos USB.
    ///
    /// Primera versión:
    /// - Registra dispositivos presentes.
    /// - Actualiza la última detección.
    /// - Conserva la primera detección.
    /// - No genera eventos de conexión.
    /// - No marca dispositivos como desconectados.
    /// </summary>
    public sealed class UsbDeviceRepository
    {
        private readonly DatabaseManager _database;

        public UsbDeviceRepository(DatabaseManager database)
        {
            _database = database ??
                throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Marca como ausentes los dispositivos USB que
        /// no aparecen en un análisis válido.
        ///
        /// No elimina registros.
        /// No modifica LastSeenUtc.
        /// No genera eventos de desconexión.
        /// </summary>
        public async Task<int> MarkMissingDevicesAsync(
            IEnumerable<UsbDeviceInfo> presentDevices,
            bool scanSucceeded)
        {
            ArgumentNullException.ThrowIfNull(presentDevices);

            // Si la detección falló, no hacemos nada.
            if (!scanSucceeded)
                return 0;

            string machineId =
                MachineIdentityService.GetMachineId();

            string nowUtc =
                DateTime.UtcNow.ToString(
                    "O",
                    CultureInfo.InvariantCulture);

            // Identificadores presentes en el análisis.
            HashSet<string> presentIds = new(
                StringComparer.OrdinalIgnoreCase);

            foreach (UsbDeviceInfo device in presentDevices)
            {
                if (!string.IsNullOrWhiteSpace(device.InstanceId))
                {
                    presentIds.Add(device.InstanceId);
                }
            }

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteTransaction transaction =
                (SqliteTransaction)await connection.BeginTransactionAsync();

            try
            {
                // Obtenemos el ordenador actual.
                await using SqliteCommand computerCommand =
                    connection.CreateCommand();

                computerCommand.Transaction = transaction;

                computerCommand.CommandText =
                    """
            SELECT ComputerId
            FROM Computers
            WHERE MachineId = $machineId;
            """;

                computerCommand.Parameters.AddWithValue(
                    "$machineId", machineId);

                object? computerResult =
                    await computerCommand.ExecuteScalarAsync();

                if (computerResult == null)
                {
                    await transaction.CommitAsync();
                    return 0;
                }

                long computerId =
                    Convert.ToInt64(computerResult);

                // Consultamos los dispositivos registrados.
                List<(long UsbDeviceId, string InstanceId)> registered =
                    new();

                await using (SqliteCommand selectCommand =
                    connection.CreateCommand())
                {
                    selectCommand.Transaction = transaction;

                    selectCommand.CommandText =
                        """
                SELECT UsbDeviceId, InstanceId
                FROM UsbDeviceRegistry
                WHERE ComputerId = $computerId
                  AND IsPresent = 1;
                """;

                    selectCommand.Parameters.AddWithValue(
                        "$computerId", computerId);

                    await using SqliteDataReader reader =
                        await selectCommand.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        registered.Add((
                            reader.GetInt64(0),
                            reader.GetString(1)
                        ));
                    }
                }

                int markedMissing = 0;

                // Marcamos los dispositivos que no aparecen.
                foreach (var registeredDevice in registered)
                {
                    if (presentIds.Contains(registeredDevice.InstanceId))
                        continue;

                    await using SqliteCommand updateCommand =
                        connection.CreateCommand();

                    updateCommand.Transaction = transaction;

                    updateCommand.CommandText =
                        """
                UPDATE UsbDeviceRegistry
                SET
                    IsPresent = 0,
                    LastScanUtc = $nowUtc
                WHERE UsbDeviceId = $usbDeviceId;
                """;

                    updateCommand.Parameters.AddWithValue(
                        "$nowUtc", nowUtc);

                    updateCommand.Parameters.AddWithValue(
                        "$usbDeviceId", registeredDevice.UsbDeviceId);

                    markedMissing +=
                        await updateCommand.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                return markedMissing;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Recupera todos los dispositivos USB conocidos
        /// del ordenador actual.
        /// </summary>
        public async Task<List<UsbDeviceRecord>> GetDevicesAsync()
        {
            List<UsbDeviceRecord> devices = new();

            string machineId =
                MachineIdentityService.GetMachineId();

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteCommand command =
                connection.CreateCommand();

            command.CommandText =
                """
        SELECT
            u.UsbDeviceId,
            u.DeviceName,
            u.Manufacturer,
            u.VendorId,
            u.ProductId,
            u.InstanceId,
            u.ParentInstanceId,
            u.FirstSeenUtc,
            u.LastSeenUtc,
            u.LastScanUtc,
            u.IsPresent,
            u.IsHub,
            u.KeepAlways,
            u.IgnoreWarnings
        FROM UsbDeviceRegistry u
        INNER JOIN Computers c
            ON c.ComputerId = u.ComputerId
        WHERE c.MachineId = $machineId
        ORDER BY
            u.IsPresent DESC,
            u.IsHub ASC,
            u.DeviceName;
        """;

            command.Parameters.AddWithValue(
                "$machineId", machineId);

            await using SqliteDataReader reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                devices.Add(new UsbDeviceRecord
                {
                    UsbDeviceId = reader.GetInt64(0),

                    DeviceName = reader.GetString(1),

                    Manufacturer = reader.IsDBNull(2)
                        ? string.Empty
                        : reader.GetString(2),

                    VendorId = reader.GetString(3),

                    ProductId = reader.GetString(4),

                    InstanceId = reader.GetString(5),

                    ParentInstanceId = reader.IsDBNull(6)
                        ? string.Empty
                        : reader.GetString(6),

                    FirstSeenUtc = DateTime.Parse(
                        reader.GetString(7),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind),

                    LastSeenUtc = DateTime.Parse(
                        reader.GetString(8),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind),

                    LastScanUtc = DateTime.Parse(
                        reader.GetString(9),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind),

                    IsPresent = reader.GetInt64(10) == 1,

                    IsHub = reader.GetInt64(11) == 1,

                    KeepAlways = reader.GetInt64(12) == 1,

                    IgnoreWarnings = reader.GetInt64(13) == 1
                });
            }

            return devices;
        }


        /// <summary>
        /// Registra los dispositivos USB presentes
        /// durante un análisis del equipo.
        ///
        /// No modifica los inventarios históricos.
        /// </summary>
        public async Task<int> RegisterPresentDevicesAsync(
            IEnumerable<UsbDeviceInfo> devices)
        {
            ArgumentNullException.ThrowIfNull(devices);

            string machineId =
                MachineIdentityService.GetMachineId();

            string nowUtc =
                DateTime.UtcNow.ToString(
                    "O",
                    CultureInfo.InvariantCulture);

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteTransaction transaction =
                (SqliteTransaction)await connection.BeginTransactionAsync();

            try
            {
                // Obtenemos el ordenador registrado.
                await using SqliteCommand computerCommand =
                    connection.CreateCommand();

                computerCommand.Transaction = transaction;

                computerCommand.CommandText =
                    """
                    SELECT ComputerId
                    FROM Computers
                    WHERE MachineId = $machineId;
                    """;

                computerCommand.Parameters.AddWithValue(
                    "$machineId", machineId);

                object? computerResult =
                    await computerCommand.ExecuteScalarAsync();

                if (computerResult == null)
                {
                    throw new InvalidOperationException(
                        "El ordenador todavía no está registrado " +
                        "en la base de datos.");
                }

                long computerId =
                    Convert.ToInt64(computerResult);

                int processed = 0;

                foreach (UsbDeviceInfo device in devices)
                {
                    if (string.IsNullOrWhiteSpace(device.InstanceId))
                        continue;

                    await using SqliteCommand command =
                        connection.CreateCommand();

                    command.Transaction = transaction;

                    command.CommandText =
                        """
                        INSERT INTO UsbDeviceRegistry
                        (
                            ComputerId,
                            InstanceId,
                            ContainerId,
                            VendorId,
                            ProductId,
                            DeviceName,
                            Manufacturer,
                            ParentInstanceId,
                            IsHub,
                            FirstSeenUtc,
                            LastSeenUtc,
                            LastScanUtc,
                            IsPresent
                        )
                        VALUES
                        (
                            $computerId,
                            $instanceId,
                            $containerId,
                            $vendorId,
                            $productId,
                            $deviceName,
                            $manufacturer,
                            $parentInstanceId,
                            $isHub,
                            $nowUtc,
                            $nowUtc,
                            $nowUtc,
                            1
                        )
                        ON CONFLICT(ComputerId, InstanceId)
                        DO UPDATE SET
                            DeviceName = excluded.DeviceName,
                            Manufacturer = excluded.Manufacturer,
                            ParentInstanceId = excluded.ParentInstanceId,
                            IsHub = excluded.IsHub,
                            LastSeenUtc = excluded.LastSeenUtc,
                            LastScanUtc = excluded.LastScanUtc,
                            IsPresent = 1;
                        """;

                    command.Parameters.AddWithValue(
                        "$computerId", computerId);

                    command.Parameters.AddWithValue(
                        "$instanceId", device.InstanceId);

                    command.Parameters.AddWithValue(
                        "$containerId",
                        string.IsNullOrWhiteSpace(device.ContainerId)
                            ? DBNull.Value
                            : device.ContainerId);

                    command.Parameters.AddWithValue(
                        "$vendorId", device.VendorId);

                    command.Parameters.AddWithValue(
                        "$productId", device.ProductId);

                    command.Parameters.AddWithValue(
                        "$deviceName", device.Name);

                    command.Parameters.AddWithValue(
                        "$manufacturer", device.Manufacturer);

                    command.Parameters.AddWithValue(
                        "$parentInstanceId", device.ParentInstanceId);

                    command.Parameters.AddWithValue(
                        "$isHub", device.IsHub ? 1 : 0);

                    command.Parameters.AddWithValue(
                        "$nowUtc", nowUtc);

                    await command.ExecuteNonQueryAsync();

                    processed++;
                }

                await transaction.CommitAsync();

                return processed;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        /// <summary>
        /// Actualiza las preferencias de conservación
        /// de un dispositivo USB registrado.
        ///
        /// Solo permite modificar dispositivos
        /// pertenecientes al ordenador actual.
        /// </summary>
        public async Task<bool> UpdatePreferencesAsync(
            long usbDeviceId,
            bool keepAlways,
            bool ignoreWarnings)
        {
            if (usbDeviceId <= 0)
                return false;

            string machineId =
                MachineIdentityService.GetMachineId();

            await using SqliteConnection connection =
                _database.OpenConnection();

            await using SqliteCommand command =
                connection.CreateCommand();

            command.CommandText =
                """
        UPDATE UsbDeviceRegistry
        SET
            KeepAlways = $keepAlways,
            IgnoreWarnings = $ignoreWarnings
        WHERE UsbDeviceId = $usbDeviceId
          AND ComputerId IN
          (
              SELECT ComputerId
              FROM Computers
              WHERE MachineId = $machineId
          );
        """;

            command.Parameters.AddWithValue(
                "$usbDeviceId", usbDeviceId);

            command.Parameters.AddWithValue(
                "$machineId", machineId);

            command.Parameters.AddWithValue(
                "$keepAlways", keepAlways ? 1 : 0);

            command.Parameters.AddWithValue(
                "$ignoreWarnings", ignoreWarnings ? 1 : 0);

            int affected =
                await command.ExecuteNonQueryAsync();

            return affected == 1;
        }
    }
}