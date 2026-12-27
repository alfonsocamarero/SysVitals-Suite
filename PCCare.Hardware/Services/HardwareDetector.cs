using System;
using System.Management;

using PCCare.Hardware.Models;

namespace PCCare.Hardware.Services
{
    /// <summary>
    /// Servicio encargado de detectar información
    /// del hardware utilizando WMI.
    ///
    /// Todas las operaciones son de solo lectura.
    /// </summary>
    public class HardwareDetector
    {
        /// <summary>
        /// Ejecuta la detección de los componentes principales.
        /// </summary>
        public HardwareInfo Detect()
        {
            HardwareInfo info = new HardwareInfo();

            DetectOperatingSystem(info);

            DetectProcessor(info);

            DetectMemory(info);

            DetectGraphicsCard(info);

            return info;
        }

        /// <summary>
        /// Detecta el sistema operativo instalado.
        /// </summary>
        private void DetectOperatingSystem(HardwareInfo info)
        {
            try
            {
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT Caption, OSArchitecture FROM Win32_OperatingSystem");

                using ManagementObjectCollection results = searcher.Get();

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        string name =
                            item["Caption"]?.ToString() ?? "Windows";

                        string architecture =
                            item["OSArchitecture"]?.ToString() ?? "";

                        info.OperatingSystem =
                            $"{name} {architecture}".Trim();

                        break;
                    }
                }
            }
            catch (ManagementException)
            {
                info.OperatingSystem = "No disponible";
            }
            catch (UnauthorizedAccessException)
            {
                info.OperatingSystem = "Acceso denegado";
            }
        }

        /// <summary>
        /// Detecta el procesador y sus núcleos.
        /// </summary>
        private void DetectProcessor(HardwareInfo info)
        {
            try
            {
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT Name, NumberOfCores, NumberOfLogicalProcessors " +
                        "FROM Win32_Processor");

                using ManagementObjectCollection results = searcher.Get();

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        info.Processor =
                            item["Name"]?.ToString()?.Trim()
                            ?? "No disponible";

                        info.ProcessorCores +=
                            Convert.ToUInt32(item["NumberOfCores"] ?? 0);

                        info.LogicalProcessors +=
                            Convert.ToUInt32(
                                item["NumberOfLogicalProcessors"] ?? 0);
                    }
                }
            }
            catch (ManagementException)
            {
                info.Processor = "No disponible";
            }
            catch (UnauthorizedAccessException)
            {
                info.Processor = "Acceso denegado";
            }
        }

        /// <summary>
        /// Obtiene la cantidad total de memoria RAM instalada.
        /// </summary>
        private void DetectMemory(HardwareInfo info)
        {
            try
            {
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");

                using ManagementObjectCollection results = searcher.Get();

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        info.TotalMemoryBytes =
                            Convert.ToUInt64(
                                item["TotalPhysicalMemory"] ?? 0);

                        break;
                    }
                }
            }
            catch (ManagementException)
            {
                info.TotalMemoryBytes = 0;
            }
            catch (UnauthorizedAccessException)
            {
                info.TotalMemoryBytes = 0;
            }
        }

        /// <summary>
        /// Detecta el adaptador gráfico y la versión
        /// de su controlador.
        /// </summary>
        private void DetectGraphicsCard(HardwareInfo info)
        {
            try
            {
                using ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT Name, DriverVersion FROM Win32_VideoController");

                using ManagementObjectCollection results = searcher.Get();

                foreach (ManagementObject item in results)
                {
                    using (item)
                    {
                        string name =
                            item["Name"]?.ToString()?.Trim() ?? "";

                        if (string.IsNullOrWhiteSpace(name))
                            continue;

                        info.GraphicsCard = name;

                        info.GraphicsDriverVersion =
                            item["DriverVersion"]?.ToString()
                            ?? "No disponible";

                        break;
                    }
                }
            }
            catch (ManagementException)
            {
                info.GraphicsCard = "No disponible";
            }
            catch (UnauthorizedAccessException)
            {
                info.GraphicsCard = "Acceso denegado";
            }
        }
    }
}