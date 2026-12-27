using System.Collections.Generic;

namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Representa un componente físico o lógico
    /// del ordenador.
    /// </summary>
    public class InventoryComponent
    {
        public string Name { get; set; } = string.Empty;

        public List<InventoryItem> Properties { get; set; } = new();
    }
}