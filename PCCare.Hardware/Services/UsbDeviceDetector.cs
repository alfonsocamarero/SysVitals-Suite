using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

using PCCare.Hardware.Models;

namespace PCCare.Hardware.Services
{
    /// <summary>
    /// Detecta los dispositivos USB presentes en Windows.
    ///
    /// Utiliza:
    /// - WMI para obtener los dispositivos.
    /// - CfgMgr32 para obtener relaciones padre-hijo.
    ///
    /// Todas las operaciones son de solo lectura.
    /// </summary>
    public class UsbDeviceDetector
    {
        private const uint CR_SUCCESS = 0;

        private static readonly Regex UsbIdPattern = new(
            @"VID_([0-9A-F]{4})&PID_([0-9A-F]{4})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex InterfacePattern = new(
            @"&MI_[0-9A-F]{2}\\",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // =============================================
        // API NATIVA DE WINDOWS
        // =============================================

        [DllImport(
            "CfgMgr32.dll",
            EntryPoint = "CM_Locate_DevNodeW",
            CharSet = CharSet.Unicode)]
        private static extern uint CM_Locate_DevNode(
            out uint deviceInstance,
            string deviceId,
            uint flags);

        [DllImport("CfgMgr32.dll")]
        private static extern uint CM_Get_Parent(
            out uint parentDeviceInstance,
            uint deviceInstance,
            uint flags);

        [DllImport("CfgMgr32.dll")]
        private static extern uint CM_Get_Device_ID_Size(
            out uint length,
            uint deviceInstance,
            uint flags);

        [DllImport(
            "CfgMgr32.dll",
            EntryPoint = "CM_Get_Device_IDW",
            CharSet = CharSet.Unicode)]
        private static extern uint CM_Get_Device_ID(
            uint deviceInstance,
            StringBuilder buffer,
            uint bufferLength,
            uint flags);

        // =============================================
        // DETECCIÓN PRINCIPAL
        // =============================================

        /// <summary>
        /// Obtiene los dispositivos USB presentes,
        /// agrupando sus interfaces.
        /// </summary>
        public List<UsbDeviceInfo> Detect()
        {
            List<UsbDeviceInfo> devices = new();

            Dictionary<string, UsbDeviceInfo> deviceMap =
                new(StringComparer.OrdinalIgnoreCase);

            List<(string ParentId, UsbInterfaceInfo Interface)>
                pendingInterfaces = new();

            // Consultamos únicamente dispositivos presentes.
            using ManagementObjectSearcher searcher = new(
                "SELECT Name, Manufacturer, DeviceID, Status, " +
                "PNPClass, Present " +
                "FROM Win32_PnPEntity " +
                "WHERE Present = TRUE");

            using ManagementObjectCollection results =
                searcher.Get();

            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    string instanceId = item["DeviceID"]?.ToString() ?? string.Empty;

                    // Solo dispositivos enumerados directamente como USB.
                    // Excluimos HID, dispositivos virtuales y otros
                    // enumeradores que también contienen VID y PID.
                    if (!instanceId.StartsWith(
                            "USB\\VID_",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Extraemos VID y PID.
                    Match match = UsbIdPattern.Match(instanceId);

                    if (!match.Success)
                        continue;

                    string name =
                        item["Name"]?.ToString()
                        ?? "Dispositivo USB";

                    string manufacturer =
                        item["Manufacturer"]?.ToString()
                        ?? string.Empty;

                    string status =
                        item["Status"]?.ToString()
                        ?? string.Empty;

                    string deviceClass =
                        item["PNPClass"]?.ToString()
                        ?? string.Empty;

                    string vendorId =
                        match.Groups[1].Value.ToUpperInvariant();

                    string productId =
                        match.Groups[2].Value.ToUpperInvariant();

                    // Obtenemos el padre mediante CfgMgr32.
                    string parentId =
                        GetParentInstanceId(instanceId);

                    // Comprobamos si es una interfaz MI_XX.
                    bool isInterface =
                        InterfacePattern.IsMatch(instanceId);

                    if (isInterface)
                    {
                        pendingInterfaces.Add((
                            parentId,
                            new UsbInterfaceInfo
                            {
                                Name = name,
                                InstanceId = instanceId,
                                DeviceClass = deviceClass,
                                Status = status
                            }));

                        continue;
                    }

                    // Dispositivo USB principal.
                    UsbDeviceInfo device = new()
                    {
                        Name = name,
                        Manufacturer = manufacturer,
                        VendorId = vendorId,
                        ProductId = productId,
                        InstanceId = instanceId,
                        ParentInstanceId = parentId,
                        Status = status,

                        // Clasificación inicial de hubs.
                        IsHub =
                            name.Contains(
                                "concentrador",
                                StringComparison.OrdinalIgnoreCase)
                            || name.Contains(
                                "hub",
                                StringComparison.OrdinalIgnoreCase)
                    };

                    devices.Add(device);

                    deviceMap[instanceId] = device;
                }
            }

            // =========================================
            // ASOCIAR INTERFACES A DISPOSITIVOS
            // =========================================

            foreach (var pending in pendingInterfaces)
            {
                if (deviceMap.TryGetValue(
                    pending.ParentId,
                    out UsbDeviceInfo? parent))
                {
                    parent.Interfaces.Add(
                        pending.Interface);
                }
            }

            // Mejoramos los nombres de los dispositivos
            // compuestos utilizando sus interfaces.
            foreach (UsbDeviceInfo device in devices)
            {
                device.Name = GetBestDeviceName(device);
            }

            // Ordenamos para facilitar las pruebas.
            return devices
                .OrderBy(d => d.IsHub)
                .ThenBy(d => d.Name)
                .ToList();
        }

        // =============================================
        // OBTENER DISPOSITIVO PADRE
        // =============================================

        /// <summary>
        /// Recupera el identificador de instancia
        /// del dispositivo padre.
        ///
        /// Si Windows no puede resolverlo,
        /// devuelve una cadena vacía.
        /// </summary>
        private static string GetParentInstanceId(
            string instanceId)
        {
            if (string.IsNullOrWhiteSpace(instanceId))
                return string.Empty;

            // 1. Localizar el dispositivo.
            uint result = CM_Locate_DevNode(
                out uint deviceInstance,
                instanceId,
                0);

            if (result != CR_SUCCESS)
                return string.Empty;

            // 2. Obtener el nodo padre.
            result = CM_Get_Parent(
                out uint parentInstance,
                deviceInstance,
                0);

            if (result != CR_SUCCESS)
                return string.Empty;

            // 3. Obtener longitud del identificador.
            result = CM_Get_Device_ID_Size(
                out uint length,
                parentInstance,
                0);

            if (result != CR_SUCCESS)
                return string.Empty;

            // Reservamos espacio para el terminador NULL.
            uint bufferLength = length + 1;

            StringBuilder buffer =
                new((int)bufferLength);

            // 4. Recuperar identificador del padre.
            result = CM_Get_Device_ID(
                parentInstance,
                buffer,
                bufferLength,
                0);

            if (result != CR_SUCCESS)
                return string.Empty;

            return buffer.ToString();
        }

        /// <summary>
        /// Obtiene el nombre más descriptivo de un dispositivo USB.
        ///
        /// Si Windows devuelve un nombre genérico para un
        /// dispositivo compuesto, intentamos utilizar
        /// el nombre de alguna de sus interfaces.
        /// </summary>
        private static string GetBestDeviceName(UsbDeviceInfo device)
        {
            // Conservamos el nombre de los concentradores.
            if (device.IsHub)
                return device.Name;

            // Solo intentamos mejorar nombres genéricos.
            bool genericName =
                device.Name.Equals(
                    "Dispositivo compuesto USB",
                    StringComparison.OrdinalIgnoreCase)
                ||
                device.Name.Equals(
                    "USB Composite Device",
                    StringComparison.OrdinalIgnoreCase);

            if (!genericName)
                return device.Name;

            // Buscamos una interfaz cuyo nombre
            // no sea genérico.
            UsbInterfaceInfo? bestInterface =
                device.Interfaces.FirstOrDefault(i =>
                    !string.IsNullOrWhiteSpace(i.Name)
                    &&
                    !i.Name.Equals(
                        "Dispositivo de entrada USB",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !i.Name.Equals(
                        "USB Input Device",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !i.Name.Equals(
                        "Dispositivo compuesto USB",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !i.Name.Equals(
                        "USB Composite Device",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !i.Name.StartsWith(
                        "Dispositivo serie USB",
                        StringComparison.OrdinalIgnoreCase)
                );

            return bestInterface?.Name ?? device.Name;
        }
    }
}