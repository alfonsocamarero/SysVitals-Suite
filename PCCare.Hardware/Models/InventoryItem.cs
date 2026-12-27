namespace PCCare.Hardware.Models
{
    /// <summary>
    /// Representa una propiedad de un componente.
    ///
    /// Ejemplo:
    /// Nombre: Fabricante
    /// Valor: ASUS
    /// </summary>
    public class InventoryItem
    {
        public string Name { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;
    }
}