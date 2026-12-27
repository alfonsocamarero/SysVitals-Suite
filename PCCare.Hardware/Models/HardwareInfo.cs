namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Contiene la información básica del hardware
    /// y del sistema operativo del ordenador.
    /// </summary>
    public class HardwareInfo
    {
        // Sistema operativo
        public string OperatingSystem { get; set; } = "No disponible";

        // Modelo del procesador
        public string Processor { get; set; } = "No disponible";

        // Número de núcleos físicos
        public uint ProcessorCores { get; set; }

        // Número de procesadores lógicos
        public uint LogicalProcessors { get; set; }

        // Memoria RAM instalada en bytes
        public ulong TotalMemoryBytes { get; set; }

        // Tarjeta gráfica
        public string GraphicsCard { get; set; } = "No disponible";

        // Versión del controlador gráfico
        public string GraphicsDriverVersion { get; set; } = "No disponible";
    }
}