using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;

namespace PCCare.Hardware.Formatting
{
    /// <summary>
    /// Traduce los nombres técnicos de las propiedades WMI
    /// y convierte sus valores a formatos comprensibles.
    /// </summary>
    public static class InventoryFormatter
    {
        private static readonly CultureInfo Culture =
            CultureInfo.GetCultureInfo("es-ES");

        // Diccionario de traducciones.
        private static readonly Dictionary<string, string> Names = new()
        {
            ["Caption"] = "Descripción",
            ["Name"] = "Nombre",
            ["Manufacturer"] = "Fabricante",
            ["Product"] = "Modelo",
            ["Model"] = "Modelo",
            ["Version"] = "Versión",
            ["BuildNumber"] = "Compilación",
            ["OSArchitecture"] = "Arquitectura",
            ["NumberOfCores"] = "Núcleos físicos",
            ["NumberOfLogicalProcessors"] = "Procesadores lógicos",
            ["MaxClockSpeed"] = "Frecuencia máxima declarada",
            ["SMBIOSBIOSVersion"] = "Versión BIOS",
            ["ReleaseDate"] = "Fecha de publicación",
            ["Capacity"] = "Capacidad",
            ["Speed"] = "Velocidad declarada",
            ["PartNumber"] = "Número de pieza",
            ["DeviceLocator"] = "Ranura",
            ["AdapterCompatibility"] = "Fabricante del adaptador",
            ["DriverVersion"] = "Versión del controlador",
            ["DriverDate"] = "Fecha del controlador",
            ["PNPDeviceID"] = "Identificador PnP",
            ["Size"] = "Capacidad",
            ["InterfaceType"] = "Interfaz",
            ["MediaType"] = "Tipo de medio",
            ["Description"] = "Descripción",
            ["MACAddress"] = "Dirección MAC",
            ["IPAddress"] = "Dirección IP",
            ["DHCPEnabled"] = "DHCP habilitado",
            ["DefaultIPGateway"] = "Puerta de enlace",
            ["DNSServerSearchOrder"] = "Servidores DNS",
            ["DeviceName"] = "Dispositivo",
            ["DeviceID"] = "Identificador del dispositivo",
            ["InfName"] = "Archivo INF"
        };

        /// <summary>
        /// Devuelve el nombre traducido de una propiedad.
        /// </summary>
        public static string FormatName(string propertyName)
        {
            return Names.TryGetValue(propertyName, out string? name)
                ? name
                : propertyName;
        }

        /// <summary>
        /// Convierte un valor WMI a un formato legible.
        /// </summary>
        public static string FormatValue(
            string className,
            string propertyName,
            object? value)
        {
            if (value == null)
                return "No disponible";

            // Los valores de tipo matriz pueden contener
            // varias IP, DNS o puertas de enlace.
            if (value is string[] strings)
            {
                return strings.Length == 0
                    ? "No disponible"
                    : string.Join(", ", strings);
            }

            // Valores booleanos.
            if (value is bool boolean)
            {
                return boolean ? "Sí" : "No";
            }

            // Capacidades expresadas en bytes.
            if (propertyName == "Capacity" ||
                propertyName == "Size")
            {
                if (ulong.TryParse(
                    value.ToString(),
                    out ulong bytes))
                {
                    double gib = bytes / 1024.0 / 1024 / 1024;

                    return $"{gib.ToString("N2", Culture)} GiB";
                }
            }

            // Frecuencia máxima del procesador.
            if (propertyName == "MaxClockSpeed")
            {
                if (double.TryParse(
                    value.ToString(),
                    CultureInfo.InvariantCulture,
                    out double mhz))
                {
                    return $"{(mhz / 1000).ToString("N2", Culture)} GHz";
                }
            }

            // Velocidad declarada de los módulos de memoria.
            if (className == "Win32_PhysicalMemory" &&
                propertyName == "Speed")
            {
                return $"{value} MT/s";
            }

            // Fechas WMI en formato DMTF.
            if (propertyName == "ReleaseDate")
            {
                try
                {
                    DateTime date =
                        ManagementDateTimeConverter.ToDateTime(
                            value.ToString()!);

                    return date.ToString("dd/MM/yyyy", Culture);
                }
                catch (FormatException)
                {
                    return value.ToString() ?? "No disponible";
                }
                catch (ArgumentOutOfRangeException)
                {
                    return value.ToString() ?? "No disponible";
                }
            }

            return Convert.ToString(
                value,
                CultureInfo.InvariantCulture
            ) ?? "No disponible";
        }
    }
}