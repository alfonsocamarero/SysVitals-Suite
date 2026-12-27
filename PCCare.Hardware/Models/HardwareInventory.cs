using System;
using System.Collections.Generic;

namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Inventario completo del ordenador.
    /// </summary>
    public class HardwareInventory
    {
        public DateTime ScanDate { get; set; } = DateTime.Now;

        public string ComputerName { get; set; } =
            Environment.MachineName;

        public List<InventoryComponent> OperatingSystem { get; set; } = new();

        public List<InventoryComponent> Processors { get; set; } = new();

        public List<InventoryComponent> Motherboards { get; set; } = new();

        public List<InventoryComponent> Bios { get; set; } = new();

        public List<InventoryComponent> MemoryModules { get; set; } = new();

        public List<InventoryComponent> GraphicsCards { get; set; } = new();

        public List<InventoryComponent> Disks { get; set; } = new();

        public List<InventoryComponent> NetworkAdapters { get; set; } = new();

        public List<InventoryComponent> Drivers { get; set; } = new();
        
        public List<UsbDeviceInfo> UsbDevices { get; set; } = new();

        public bool UsbScanSucceeded { get; set; }

        /// <summary>
        /// Representación de los USB como componentes
        /// del inventario general.
        /// </summary>
        public List<InventoryComponent> UsbComponents { get; set; } = new();

        // Errores encontrados durante el inventario.
        public List<string> Errors { get; set; } = new();
    }
}