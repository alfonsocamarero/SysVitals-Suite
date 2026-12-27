using System.Collections.Generic;

namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Representa un dispositivo USB principal.
    /// Puede contener varias interfaces.
    /// </summary>
    public class UsbDeviceInfo
    {
        public string Name { get; set; } = string.Empty;

        public string Manufacturer { get; set; } = string.Empty;

        public string VendorId { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public string InstanceId { get; set; } = string.Empty;

        public string ContainerId { get; set; } = string.Empty;

        public string ParentInstanceId { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public bool IsHub { get; set; }

        public List<UsbInterfaceInfo> Interfaces { get; set; } = new();
    }
}