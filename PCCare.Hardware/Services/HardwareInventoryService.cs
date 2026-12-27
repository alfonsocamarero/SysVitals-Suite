using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;

using PCCare.Hardware.Models;
using PCCare.Hardware.Formatting;

namespace PCCare.Hardware.Services
{
    /// <summary>
    /// Servicio encargado de recopilar el inventario
    /// del hardware y del sistema operativo.
    ///
    /// Todas las consultas son de solo lectura.
    /// </summary>
    public class HardwareInventoryService
    {
        /// <summary>
        /// Obtiene el inventario completo.
        /// </summary>
        public HardwareInventory Scan()
        {
            HardwareInventory inventory = new();

            inventory.OperatingSystem = Query(
                inventory,
                "Win32_OperatingSystem",
                "Caption",
                "Version",
                "BuildNumber",
                "OSArchitecture"
            );

            inventory.Processors = Query(
                inventory,
                "Win32_Processor",
                "Name",
                "Manufacturer",
                "NumberOfCores",
                "NumberOfLogicalProcessors",
                "MaxClockSpeed"
            );

            inventory.Motherboards = Query(
                inventory,
                "Win32_BaseBoard",
                "Manufacturer",
                "Product",
                "Version"
            );

            inventory.Bios = Query(
                inventory,
                "Win32_BIOS",
                "Manufacturer",
                "SMBIOSBIOSVersion",
                "ReleaseDate"
            );

            inventory.MemoryModules = Query(
                inventory,
                "Win32_PhysicalMemory",
                "Manufacturer",
                "Capacity",
                "Speed",
                "PartNumber",
                "DeviceLocator"
            );

            inventory.GraphicsCards = Query(
                inventory,
                "Win32_VideoController",
                "Name",
                "AdapterCompatibility",
                "DriverVersion",
                "PNPDeviceID"
            );

            inventory.Disks = Query(
                inventory,
                "Win32_DiskDrive",
                "Model",
                "Size",
                "InterfaceType",
                "MediaType"
            );

            inventory.NetworkAdapters = QueryInternal(
                inventory,
                "Win32_NetworkAdapterConfiguration",
                "IPEnabled = TRUE",
                new[]
                {
                    "Description",
                    "MACAddress",
                    "IPAddress",
                    "DHCPEnabled",
                    "DefaultIPGateway",
                    "DNSServerSearchOrder"
                }
            );

            inventory.Drivers = Query(
                inventory,
                "Win32_PnPSignedDriver",
                "DeviceName",
                "Manufacturer",
                "DriverVersion",
                "DriverDate",
                "DeviceID",
                "InfName"
            );

            // =============================================
            // DISPOSITIVOS USB
            // =============================================

            try
            {
                UsbDeviceDetector usbDetector = new();

                inventory.UsbDevices = usbDetector.Detect();

                inventory.UsbComponents =
                    UsbInventoryMapper.Map(inventory.UsbDevices);

                inventory.UsbScanSucceeded = true;
            }
            catch (Exception ex)
            {
                inventory.UsbScanSucceeded = false;

                inventory.Errors.Add(
                    $"USB: Error durante la detección. {ex.Message}");
            }

            return inventory;
        }

        /// <summary>
        /// Ejecuta una consulta WMI y transforma
        /// los resultados en componentes del inventario.
        /// </summary>
        private static List<InventoryComponent> Query(
            HardwareInventory inventory,
            string className,
            string firstProperty,
            params string[] remainingProperties)
        {
            return QueryInternal(
                inventory,
                className,
                null,
                new[] { firstProperty }
                    .Concat(remainingProperties)
                    .ToArray()
            );
        }

        /// <summary>
        /// Obtiene un nombre descriptivo para cada componente.
        /// </summary>
        private static string GetComponentName(
            string className,
            ManagementObject item,
            int index)
        {
            string? propertyName = className switch
            {
                "Win32_OperatingSystem" => "Caption",
                "Win32_Processor" => "Name",
                "Win32_BaseBoard" => "Product",
                "Win32_BIOS" => "SMBIOSBIOSVersion",
                "Win32_PhysicalMemory" => "DeviceLocator",
                "Win32_VideoController" => "Name",
                "Win32_DiskDrive" => "Model",
                "Win32_NetworkAdapterConfiguration" => "Description",
                "Win32_PnPSignedDriver" => "DeviceName",
                _ => null
            };

            if (propertyName == null)
                return $"{className} #{index}";

            string? value = item[propertyName]?.ToString()?.Trim();

            if (string.IsNullOrWhiteSpace(value))
                return $"{className} #{index}";

            return value;
        }

        /// <summary>
        /// Motor genérico de consultas WMI.
        /// </summary>
        private static List<InventoryComponent> QueryInternal(
            HardwareInventory inventory,
            string className,
            string? filter,
            string[] properties)
        {
            List<InventoryComponent> components = new();

            try
            {
                string query =
                    $"SELECT {string.Join(", ", properties)} FROM {className}";

                if (!string.IsNullOrWhiteSpace(filter))
                {
                    query += $" WHERE {filter}";
                }

                using ManagementObjectSearcher searcher =
                    new(query);

                using ManagementObjectCollection results =
                    searcher.Get();

                int index = 0;

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        index++;

                        InventoryComponent component = new()
                        {
                            Name = GetComponentName(className, item, index)
                        };

                        foreach (string property in properties)
                        {
                            object? value = item[property];

                            component.Properties.Add(
                                new InventoryItem
                                {
                                    Name = InventoryFormatter.FormatName(property),

                                    Value = InventoryFormatter.FormatValue(
                                        className,
                                        property,
                                        value)
                                }
                            );
                        }

                        components.Add(component);
                    }
                }
            }
            catch (ManagementException ex)
            {
                inventory.Errors.Add(
                    $"{className}: {ex.Message}"
                );
            }
            catch (UnauthorizedAccessException ex)
            {
                inventory.Errors.Add(
                    $"{className}: Acceso denegado. {ex.Message}"
                );
            }
            catch (System.Runtime.InteropServices.COMException ex)
            {
                inventory.Errors.Add(
                    $"{className}: Error COM. {ex.Message}"
                );
            }

            return components;
        }
    }
}