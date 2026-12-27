namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Representa una interfaz de un dispositivo USB.
    /// </summary>
    public class UsbInterfaceInfo
    {
        public string Name { get; set; } = string.Empty;

        public string InstanceId { get; set; } = string.Empty;

        public string DeviceClass { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;
    }
}