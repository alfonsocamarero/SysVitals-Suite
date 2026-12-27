using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

using PCCare.Hardware.Models;

namespace PCCare.Hardware.Export
{
    /// <summary>
    /// Servicio de exportación del inventario.
    ///
    /// Permite guardar:
    /// - JSON estructurado.
    /// - CSV compatible con Excel.
    ///
    /// No realiza consultas WMI.
    /// </summary>
    public static class InventoryExportService
    {
        // =====================================================
        // EXPORTACIÓN JSON
        // =====================================================

        /// <summary>
        /// Guarda el inventario completo en formato JSON.
        /// </summary>
        public static async Task ExportJsonAsync(
            HardwareInventory inventory,
            string filePath)
        {
            ArgumentNullException.ThrowIfNull(inventory);

            JsonSerializerOptions options = new()
            {
                WriteIndented = true
            };

            await using FileStream stream = new(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None);

            await JsonSerializer.SerializeAsync(
                stream,
                inventory,
                options);
        }

        // =====================================================
        // EXPORTACIÓN CSV
        // =====================================================

        /// <summary>
        /// Guarda el inventario completo en formato CSV.
        ///
        /// Cada fila representa una propiedad
        /// de un dispositivo.
        /// </summary>
        public static async Task ExportCsvAsync(
            HardwareInventory inventory,
            string filePath)
        {
            ArgumentNullException.ThrowIfNull(inventory);

            // UTF-8 con BOM para facilitar la lectura
            // de caracteres españoles en Excel.
            UTF8Encoding encoding = new(true);

            await using FileStream stream = new(
                filePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None);

            await using StreamWriter writer = new(
                stream,
                encoding);

            // Cabecera del archivo CSV.
            await writer.WriteLineAsync(
                "Equipo;Fecha análisis;Categoría;Dispositivo;Propiedad;Valor");

            foreach (var category in GetCategories(inventory))
            {
                foreach (InventoryComponent component in category.Components)
                {
                    foreach (InventoryItem property in component.Properties)
                    {
                        string[] fields =
                        {
                            inventory.ComputerName,

                            inventory.ScanDate.ToString(
                                "dd/MM/yyyy HH:mm:ss",
                                CultureInfo.InvariantCulture),

                            category.Name,

                            component.Name,

                            property.Name,

                            property.Value
                        };

                        string line = string.Join(
                            ";",
                            Array.ConvertAll(
                                fields,
                                EscapeCsvField));

                        await writer.WriteLineAsync(line);
                    }
                }
            }
        }

        // =====================================================
        // CATEGORÍAS
        // =====================================================

        /// <summary>
        /// Devuelve todas las categorías del inventario.
        /// </summary>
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

        // =====================================================
        // FORMATO CSV
        // =====================================================

        /// <summary>
        /// Escapa correctamente los campos CSV.
        ///
        /// También neutraliza valores que podrían
        /// interpretarse como fórmulas al abrirlos
        /// en una hoja de cálculo.
        /// </summary>
        private static string EscapeCsvField(string? value)
        {
            string text = value ?? string.Empty;

            // Evitamos que un valor procedente del hardware
            // se interprete como fórmula en Excel.
            string trimmed = text.TrimStart();

            if (trimmed.Length > 0 &&
                (trimmed[0] == '=' ||
                 trimmed[0] == '+' ||
                 trimmed[0] == '-' ||
                 trimmed[0] == '@' ||
                 trimmed[0] == '＝' ||
                 trimmed[0] == '＋' ||
                 trimmed[0] == '－' ||
                 trimmed[0] == '＠'))
            {
                text = "\t" + text;
            }

            // Duplicamos las comillas internas.
            text = text.Replace("\"", "\"\"");

            // Todos los campos se escriben entre comillas.
            return $"\"{text}\"";
        }
    }
}