using System.Collections.Generic;
using System.Linq;

using PCCare.Hardware.Models;

namespace PCCare.Hardware.Services
{
    /// <summary>
    /// Convierte dispositivos USB detectados
    /// en componentes del inventario general.
    ///
    /// No realiza consultas WMI ni modifica datos.
    /// </summary>
    public static class UsbInventoryMapper
    {
        /// <summary>
        /// Convierte una lista de dispositivos USB.
        /// </summary>
        public static List<InventoryComponent> Map(
            IEnumerable<UsbDeviceInfo> devices)
        {
            return devices
                .Select(MapDevice)
                .ToList();
        }

        /// <summary>
        /// Convierte un dispositivo USB en
        /// un componente del inventario.
        /// </summary>
        private static InventoryComponent MapDevice(
            UsbDeviceInfo device)
        {
            InventoryComponent component = new()
            {
                Name = device.Name
            };

            Add(component, "Tipo",
                device.IsHub
                    ? "Concentrador USB"
                    : "Dispositivo USB");

            Add(component, "Fabricante", device.Manufacturer);

            Add(component, "VID", device.VendorId);

            Add(component, "PID", device.ProductId);

            Add(component, "VID:PID",
                $"{device.VendorId}:{device.ProductId}");

            Add(component, "InstanceId", device.InstanceId);

            Add(component, "ParentInstanceId",
                device.ParentInstanceId);

            Add(component, "ContainerId",
                device.ContainerId);

            Add(component, "Estado", device.Status);

            Add(component, "Número de interfaces",
                device.Interfaces.Count.ToString());

            // Guardamos las interfaces como propiedades
            // del dispositivo principal.
            for (int i = 0; i < device.Interfaces.Count; i++)
            {
                UsbInterfaceInfo usbInterface =
                    device.Interfaces[i];

                int number = i + 1;

                Add(component,
                    $"Interfaz {number} - Nombre",
                    usbInterface.Name);

                Add(component,
                    $"Interfaz {number} - Clase",
                    usbInterface.DeviceClass);

                Add(component,
                    $"Interfaz {number} - InstanceId",
                    usbInterface.InstanceId);

                Add(component,
                    $"Interfaz {number} - Estado",
                    usbInterface.Status);
            }

            return component;
        }

        /// <summary>
        /// Añade una propiedad al componente.
        /// </summary>
        private static void Add(
            InventoryComponent component,
            string name,
            string value)
        {
            component.Properties.Add(
                new InventoryItem
                {
                    Name = name,
                    Value = value ?? string.Empty
                });
        }
    }
}