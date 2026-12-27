using System;

namespace PCCare.Data.Repositories
{
    /// <summary>
    /// Representa un dispositivo USB registrado
    /// en la base de datos histórica.
    /// </summary>
    public sealed class UsbDeviceRecord
    {
        public long UsbDeviceId { get; set; }

        public string DeviceName { get; set; } = string.Empty;

        public string Manufacturer { get; set; } = string.Empty;

        public string VendorId { get; set; } = string.Empty;

        public string ProductId { get; set; } = string.Empty;

        public string InstanceId { get; set; } = string.Empty;

        public string ParentInstanceId { get; set; } = string.Empty;

        public DateTime FirstSeenUtc { get; set; }

        public DateTime LastSeenUtc { get; set; }

        public DateTime LastScanUtc { get; set; }

        public bool IsPresent { get; set; }

        public bool IsHub { get; set; }

        public bool KeepAlways { get; set; }

        public bool IgnoreWarnings { get; set; }

        // =====================================================
        // MANTENIMIENTO USB
        // =====================================================

        /// <summary>
        /// Indica si el dispositivo está protegido
        /// frente a recomendaciones de limpieza.
        /// </summary>
        public bool IsProtected =>
            KeepAlways || IsHub;

        /// <summary>
        /// Indica si el dispositivo necesita revisión.
        ///
        /// No incluye concentradores, dispositivos protegidos
        /// ni aquellos cuyos avisos están desactivados.
        /// </summary>
        public bool RequiresReview =>
            !IsPresent
            && !IsProtected
            && !IgnoreWarnings
            && DaysSinceLastSeen >= 90;

        /// <summary>
        /// Devuelve el estado de mantenimiento.
        /// </summary>
        public string MaintenanceStatus
        {
            get
            {
                if (KeepAlways)
                    return "Protegido";

                if (IsHub)
                    return "Infraestructura USB";

                if (IgnoreWarnings)
                    return "Avisos desactivados";

                if (IsPresent)
                    return "En uso";

                int days = DaysSinceLastSeen;

                if (days < 30)
                    return "Sin actividad reciente";

                if (days < 90)
                    return "Inactivo";

                if (days < 180)
                    return "Revisar";

                return "Posiblemente obsoleto";
            }
        }

        /// <summary>
        /// Explicación del estado de mantenimiento.
        /// </summary>
        public string MaintenanceDescription
        {
            get
            {
                if (KeepAlways)
                {
                    return "Este dispositivo está marcado para conservarse " +
                           "siempre y no generará recomendaciones de limpieza.";
                }

                if (IsHub)
                {
                    return "Este concentrador USB forma parte de la " +
                           "infraestructura de conexión del equipo.";
                }

                if (IgnoreWarnings)
                {
                    return "Las advertencias de mantenimiento están " +
                           "desactivadas para este dispositivo.";
                }

                if (IsPresent)
                {
                    return "El dispositivo está conectado actualmente.";
                }

                int days = DaysSinceLastSeen;

                if (days < 30)
                {
                    return $"El dispositivo lleva {days} días sin detectarse. " +
                           "No requiere ninguna acción.";
                }

                if (days < 90)
                {
                    return $"El dispositivo lleva {days} días sin detectarse. " +
                           "Puedes revisar si todavía lo utilizas.";
                }

                if (days < 180)
                {
                    return $"El dispositivo lleva {days} días sin detectarse. " +
                           "Conviene comprobar si sigue siendo necesario.";
                }

                return $"El dispositivo lleva {days} días sin detectarse. " +
                       "Podría ser un dispositivo que ya no utilizas. " +
                       "Revisa su utilidad antes de tomar cualquier decisión.";
            }
        }

        // Propiedades calculadas para la interfaz.

        public string StatusText =>
            IsPresent ? "Conectado" : "Ausente";

        public string VendorProductId =>
            $"{VendorId}:{ProductId}";

        public DateTime FirstSeenLocal =>
            FirstSeenUtc.ToLocalTime();

        public DateTime LastSeenLocal =>
            LastSeenUtc.ToLocalTime();

        public int DaysSinceLastSeen =>
            Math.Max(
                0,
                (int)(DateTime.UtcNow - LastSeenUtc).TotalDays);
    }
}