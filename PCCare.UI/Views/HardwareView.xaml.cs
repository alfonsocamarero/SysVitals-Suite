using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

using FontAwesome.Sharp;


using PCCare.Hardware.Models;
using PCCare.Hardware.Services;
using PCCare.Hardware.Export;
using PCCare.Data.Database;
using PCCare.Data.Repositories;

namespace PCCare.UI.Views
{
    /// <summary>
    /// Pantalla de inventario del equipo.
    ///
    /// Permite:
    /// - Analizar el hardware.
    /// - Consultar categorías.
    /// - Seleccionar dispositivos.
    /// - Mostrar propiedades.
    /// - Buscar en todo el inventario.
    /// </summary>
    public partial class HardwareView : UserControl
    {
        // Servicio encargado de consultar WMI.
        private readonly HardwareInventoryService _inventoryService = new();

        // Inventario completo, sin filtros.
        private HardwareInventory? _inventory;

        // Administrador de la base de datos SQLite.
        private readonly DatabaseManager _database = new();

        // Repositorio de inventarios históricos.
        private readonly InventoryRepository _inventoryRepository;

        // Repositorio del registro histórico USB.
        private readonly UsbDeviceRepository _usbRepository;

        // Categorías originales.
        private List<InventoryCategory> _allCategories = new();

        // Categorías actualmente visibles.
        private List<InventoryCategory> _categories = new();

        // Indica si hay un análisis en curso.
        private bool _isScanning;

        public HardwareView()
        {
            InitializeComponent();

            // Inicializamos el repositorio SQLite.
            _inventoryRepository = new InventoryRepository(_database);
            _usbRepository = new UsbDeviceRepository(_database);

            BtnExport.IsEnabled = false;

            Loaded += HardwareView_Loaded;
        }

        // =====================================================
        // CARGA DEL INVENTARIO
        // =====================================================

        private async void HardwareView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -= HardwareView_Loaded;

            // Primera carga: solo consultar.
            await LoadInventoryAsync(saveToDatabase: false);
        }

        private async void BtnRefresh_Click(
            object sender,
            RoutedEventArgs e)
        {
            // Actualización manual: consultar y guardar.
            await LoadInventoryAsync(saveToDatabase: true);
        }

        // =====================================================
        // EXPORTACIÓN DEL INVENTARIO
        // =====================================================

        /// <summary>
        /// Permite exportar el inventario completo
        /// a JSON o CSV.
        /// </summary>
        private async void BtnExport_Click(
            object sender,
            RoutedEventArgs e)
        {
            // No permitimos exportar si todavía
            // no tenemos un inventario válido.
            if (_inventory == null)
            {
                MessageBox.Show(
                    "Primero debes realizar un análisis del equipo.",
                    "PC Care Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            // Configuramos el diálogo de guardado.
            SaveFileDialog dialog = new()
            {
                Title = "Exportar inventario del equipo",

                FileName =
                    $"PCCare_{_inventory.ComputerName}_" +
                    $"{_inventory.ScanDate:yyyyMMdd_HHmmss}",

                Filter =
                    "Archivo JSON (*.json)|*.json|" +
                    "Archivo CSV (*.csv)|*.csv",

                FilterIndex = 1,

                AddExtension = true,

                OverwritePrompt = true
            };

            // Si el usuario cancela, no hacemos nada.
            if (dialog.ShowDialog() != true)
                return;

            BtnExport.IsEnabled = false;

            try
            {
                // Guardamos una referencia al inventario
                // que queremos exportar.
                HardwareInventory inventoryToExport = _inventory;

                string filePath = dialog.FileName;

                // Formato seleccionado en el diálogo.
                if (dialog.FilterIndex == 1)
                {
                    await InventoryExportService.ExportJsonAsync(
                        inventoryToExport,
                        filePath);
                }
                else
                {
                    await InventoryExportService.ExportCsvAsync(
                        inventoryToExport,
                        filePath);
                }

                MessageBox.Show(
                    $"Inventario exportado correctamente.\n\n{filePath}",
                    "PC Care Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"No se ha podido exportar el inventario.\n\n{ex.Message}",
                    "PC Care Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                BtnExport.IsEnabled = true;
            }
        }

        /// <summary>
        /// Obtiene el inventario del equipo.
        ///
        /// Si saveToDatabase es true, guarda una nueva
        /// instantánea histórica en SQLite.
        /// </summary>
        private async Task LoadInventoryAsync(bool saveToDatabase)
        {
            if (_isScanning)
                return;

            _isScanning = true;

            BtnRefresh.IsEnabled = false;
            BtnExport.IsEnabled = false;

            TxtStatus.Text = "Analizando componentes del equipo...";

            try
            {
                // =================================================
                // 1. CONSULTAR HARDWARE
                // =================================================

                HardwareInventory result = await Task.Run(
                    () => _inventoryService.Scan());

                // Conservamos el inventario obtenido.
                _inventory = result;

                // =================================================
                // REGISTRO Y CONTROL DE PRESENCIA USB
                // =================================================

                if (result.UsbScanSucceeded)
                {
                    try
                    {
                        // 1. Registramos los dispositivos presentes.
                        int registeredUsb =
                            await _usbRepository.RegisterPresentDevicesAsync(
                                result.UsbDevices);

                        // 2. Marcamos como ausentes los que ya
                        // no aparecen en el análisis.
                        int missingUsb =
                            await _usbRepository.MarkMissingDevicesAsync(
                                result.UsbDevices,
                                result.UsbScanSucceeded);

                        System.Diagnostics.Debug.WriteLine(
                            $"USB registrados: {registeredUsb} | " +
                            $"USB ausentes: {missingUsb}");
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(
                            $"Registro histórico USB: {ex.Message}");
                    }
                }

                // =================================================
                // 2. ACTUALIZAR LA INTERFAZ
                // =================================================

                BuildCategories();

                UpdateHardwareSummary();

                ApplySearchFilter();

                int total = _allCategories.Sum(
                    category => category.Components.Count);

                TxtStatus.Text =
                    $"Inventario completado: {total} componentes encontrados.";

                if (_inventory.Errors.Count > 0)
                {
                    TxtStatus.Text +=
                        $" Advertencia: {_inventory.Errors.Count} consultas con errores.";
                }

                UpdateSummary();

                // =================================================
                // 3. GUARDAR EN SQLITE
                // =================================================

                if (saveToDatabase)
                {
                    TxtStatus.Text += " Guardando en SQLite...";

                    try
                    {
                        // Guardamos la instantánea completa.
                        long inventoryId =
                            await _inventoryRepository.SaveAsync(_inventory);

                        // Consultamos el historial.
                        List<InventoryRecord> history =
                            await _inventoryRepository.GetInventoriesAsync();

                        TxtStatus.Text =
                            $"Inventario guardado correctamente. " +
                            $"ID: {inventoryId} | " +
                            $"Componentes: {total} | " +
                            $"Inventarios históricos: {history.Count}";

                        if (_inventory.Errors.Count > 0)
                        {
                            TxtStatus.Text +=
                                $" | Advertencias: {_inventory.Errors.Count}";
                        }

                        TxtSummary.Text +=
                            $" | Inventario guardado: #{inventoryId}";
                    }
                    catch (Exception ex)
                    {
                        // El inventario permanece disponible en pantalla
                        // aunque falle su almacenamiento.
                        TxtStatus.Text =
                            "El análisis ha finalizado, pero no se ha podido " +
                            "guardar el inventario en SQLite.";

                        MessageBox.Show(
                            $"Error al guardar el inventario:\n\n{ex.Message}",
                            "PC Care Manager",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Error al realizar el inventario.";

                MessageBox.Show(
                    ex.Message,
                    "PC Care Manager",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                BtnRefresh.IsEnabled = true;

                BtnExport.IsEnabled = _inventory != null;

                _isScanning = false;
            }
        }

        // =====================================================
        // RESUMEN DEL HARDWARE
        // =====================================================

        /// <summary>
        /// Actualiza las cuatro tarjetas utilizando
        /// los datos del inventario existente.
        /// </summary>
        private void UpdateHardwareSummary()
        {
            if (_inventory == null)
                return;

            UpdateCpuSummary();
            UpdateRamSummary();
            UpdateGpuSummary();
            UpdateStorageSummary();
        }

        /// <summary>
        /// Busca el valor de una propiedad ya traducida.
        /// </summary>
        private static string GetProperty(
            InventoryComponent component,
            string propertyName)
        {
            return component.Properties
                .FirstOrDefault(p => p.Name == propertyName)?
                .Value ?? "No disponible";
        }

        /// <summary>
        /// Obtiene un número desde una propiedad.
        /// </summary>
        private static uint GetUIntProperty(
            InventoryComponent component,
            string propertyName)
        {
            string value = GetProperty(component, propertyName);

            return uint.TryParse(value, out uint result)
                ? result
                : 0;
        }

        /// <summary>
        /// Actualiza el resumen del procesador.
        /// </summary>
        private void UpdateCpuSummary()
        {
            var processors = _inventory!.Processors;

            if (processors.Count == 0)
            {
                TxtSummaryCpu.Text = "No disponible";
                TxtSummaryCpuDetails.Text = "Sin información";
                return;
            }

            InventoryComponent cpu = processors[0];

            TxtSummaryCpu.Text = GetProperty(cpu, "Nombre");

            uint cores = (uint)processors.Sum(
                p => (long)GetUIntProperty(p, "Núcleos físicos"));

            uint threads = (uint)processors.Sum(
                p => (long)GetUIntProperty(p, "Procesadores lógicos"));

            TxtSummaryCpuDetails.Text =
                $"{cores} núcleos | {threads} hilos";
        }

        /// <summary>
        /// Actualiza el resumen de memoria RAM.
        /// </summary>
        private void UpdateRamSummary()
        {
            var modules = _inventory!.MemoryModules;

            if (modules.Count == 0)
            {
                TxtSummaryRam.Text = "No disponible";
                TxtSummaryRamDetails.Text = "Sin módulos detectados";
                return;
            }

            double totalGiB = 0;

            foreach (InventoryComponent module in modules)
            {
                string capacity = GetProperty(module, "Capacidad");

                if (TryParseGiB(capacity, out double gib))
                {
                    totalGiB += gib;
                }
            }

            TxtSummaryRam.Text =
                $"{totalGiB.ToString("N1", CultureInfo.GetCultureInfo("es-ES"))} GiB";

            TxtSummaryRamDetails.Text =
                $"{modules.Count} módulos detectados";
        }

        /// <summary>
        /// Actualiza el resumen gráfico.
        /// </summary>
        private void UpdateGpuSummary()
        {
            var graphics = _inventory!.GraphicsCards;

            if (graphics.Count == 0)
            {
                TxtSummaryGpu.Text = "No disponible";
                TxtSummaryGpuDetails.Text = "Sin adaptadores detectados";
                return;
            }

            InventoryComponent gpu = graphics[0];

            TxtSummaryGpu.Text = gpu.Name;

            string driver = GetProperty(
                gpu,
                "Versión del controlador");

            TxtSummaryGpuDetails.Text =
                $"Controlador: {driver}";
        }

        /// <summary>
        /// Actualiza el resumen de almacenamiento.
        /// </summary>
        private void UpdateStorageSummary()
        {
            var disks = _inventory!.Disks;

            if (disks.Count == 0)
            {
                TxtSummaryStorage.Text = "No disponible";
                TxtSummaryStorageDetails.Text = "Sin discos detectados";
                return;
            }

            double totalGiB = 0;

            foreach (InventoryComponent disk in disks)
            {
                string capacity = GetProperty(disk, "Capacidad");

                if (TryParseGiB(capacity, out double gib))
                {
                    totalGiB += gib;
                }
            }

            TxtSummaryStorage.Text =
                $"{disks.Count} discos";

            TxtSummaryStorageDetails.Text =
                $"Capacidad total: " +
                $"{totalGiB.ToString("N1", CultureInfo.GetCultureInfo("es-ES"))} GiB";
        }

        /// <summary>
        /// Convierte una capacidad formateada en GiB
        /// a un valor numérico.
        /// </summary>
        private static bool TryParseGiB(
            string value,
            out double gib)
        {
            gib = 0;

            string numericValue = value
                .Replace("GiB", "", StringComparison.OrdinalIgnoreCase)
                .Trim();

            return double.TryParse(
                numericValue,
                NumberStyles.Number,
                CultureInfo.GetCultureInfo("es-ES"),
                out gib);
        }

        // =====================================================
        // CATEGORÍAS
        // =====================================================

        /// <summary>
        /// Construye las categorías del inventario completo,
        /// incluyendo los dispositivos USB.
        /// </summary>
        private void BuildCategories()
        {
            if (_inventory == null)
                return;

            _allCategories = new List<InventoryCategory>
    {
        new(
            "Sistema operativo",
            IconChar.Windows,
            _inventory.OperatingSystem
        ),

        new(
            "Procesadores",
            IconChar.Microchip,
            _inventory.Processors
        ),

        new(
            "Placa base",
            IconChar.Server,
            _inventory.Motherboards
        ),

        new(
            "BIOS / UEFI",
            IconChar.Cog,
            _inventory.Bios
        ),

        new(
            "Memoria RAM",
            IconChar.Memory,
            _inventory.MemoryModules
        ),

        new(
            "Tarjetas gráficas",
            IconChar.Desktop,
            _inventory.GraphicsCards
        ),

        new(
            "Discos",
            IconChar.Hdd,
            _inventory.Disks
        ),

        new(
            "Adaptadores de red",
            IconChar.NetworkWired,
            _inventory.NetworkAdapters
        ),

        new(
            "Controladores",
            IconChar.Tools,
            _inventory.Drivers
        ),

        // =============================================
        // NUEVA CATEGORÍA USB
        // =============================================

        new(
            "Dispositivos USB",
            IconChar.Usb,
            _inventory.UsbComponents
        )
    };
        }

        // =====================================================
        // BUSCADOR
        // =====================================================

        /// <summary>
        /// Se ejecuta cada vez que cambia el texto.
        /// </summary>
        private void TxtSearch_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            // Durante la inicialización puede no existir
            // todavía el resto de los controles.
            if (!IsLoaded)
                return;

            ApplySearchFilter();
        }

        /// <summary>
        /// Borra el texto de búsqueda.
        /// </summary>
        private void BtnClearSearch_Click(
            object sender,
            RoutedEventArgs e)
        {
            TxtSearch.Clear();

            TxtSearch.Focus();
        }

        /// <summary>
        /// Filtra todas las categorías y dispositivos
        /// utilizando el texto introducido.
        /// </summary>
        private void ApplySearchFilter()
        {
            string search = TxtSearch.Text.Trim();

            // Conservamos la selección si sigue existiendo.
            string? previousCategory =
                (LstCategories.SelectedItem as InventoryCategory)?.Name;

            InventoryComponent? previousComponent =
                LstComponents.SelectedItem as InventoryComponent;

            // Sin búsqueda: mostramos todo.
            if (string.IsNullOrWhiteSpace(search))
            {
                _categories = _allCategories;
            }
            else
            {
                _categories = new List<InventoryCategory>();

                foreach (InventoryCategory category in _allCategories)
                {
                    // Si coincide el nombre de la categoría,
                    // mostramos todos sus componentes.
                    bool categoryMatches =
                        category.Name.Contains(
                            search,
                            StringComparison.OrdinalIgnoreCase);

                    List<InventoryComponent> matches =
                        categoryMatches
                            ? category.Components
                            : category.Components
                                .Where(component =>
                                    ComponentMatches(component, search))
                                .ToList();

                    if (matches.Count > 0)
                    {
                        _categories.Add(
                            new InventoryCategory(
                                category.Name,
                                category.Icon,
                                matches
                            ));
                    }
                }
            }

            // Actualizamos las categorías visibles.
            LstCategories.ItemsSource = null;
            LstCategories.ItemsSource = _categories;

            // Intentamos conservar la categoría seleccionada.
            InventoryCategory? selectedCategory =
                _categories.FirstOrDefault(
                    category => category.Name == previousCategory);

            if (selectedCategory != null)
            {
                LstCategories.SelectedItem = selectedCategory;
            }
            else if (_categories.Count > 0)
            {
                LstCategories.SelectedIndex = 0;
            }
            else
            {
                LstComponents.ItemsSource = null;
                GridProperties.ItemsSource = null;
            }

            // Conservamos el dispositivo si continúa visible.
            if (previousComponent != null &&
                LstComponents.ItemsSource != null)
            {
                foreach (object item in LstComponents.Items)
                {
                    if (ReferenceEquals(item, previousComponent))
                    {
                        LstComponents.SelectedItem = item;
                        break;
                    }
                }
            }

            UpdateSummary();
        }

        /// <summary>
        /// Comprueba si un componente coincide
        /// con el texto buscado.
        ///
        /// Busca en:
        /// - Nombre del dispositivo.
        /// - Nombre de cada propiedad.
        /// - Valor de cada propiedad.
        /// </summary>
        private static bool ComponentMatches(
            InventoryComponent component,
            string search)
        {
            // Buscar en el nombre del componente.
            if (component.Name.Contains(
                search,
                StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Buscar en sus propiedades.
            foreach (InventoryItem property in component.Properties)
            {
                if (property.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (property.Value.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Selecciona la categoría correspondiente
        /// cuando el usuario pulsa una tarjeta.
        /// </summary>
        private void SummaryCard_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            string? categoryName = button.Tag?.ToString();

            if (string.IsNullOrWhiteSpace(categoryName))
                return;

            // Limpiamos la búsqueda para mostrar
            // todas las categorías.
            if (!string.IsNullOrWhiteSpace(TxtSearch.Text))
            {
                TxtSearch.Clear();
            }

            InventoryCategory? category =
                _categories.FirstOrDefault(
                    c => c.Name == categoryName);

            if (category == null)
                return;

            LstCategories.SelectedItem = category;

            LstCategories.ScrollIntoView(category);
        }

        // =====================================================
        // SELECCIÓN DE CATEGORÍAS
        // =====================================================

        private void LstCategories_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (LstCategories.SelectedItem is not InventoryCategory category)
            {
                LstComponents.ItemsSource = null;
                GridProperties.ItemsSource = null;
                return;
            }

            LstComponents.ItemsSource = category.Components;

            GridProperties.ItemsSource = null;

            if (category.Components.Count > 0)
            {
                LstComponents.SelectedIndex = 0;
            }
        }

        // =====================================================
        // SELECCIÓN DE DISPOSITIVOS
        // =====================================================

        private void LstComponents_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (LstComponents.SelectedItem is InventoryComponent component)
            {
                GridProperties.ItemsSource = component.Properties;
            }
            else
            {
                GridProperties.ItemsSource = null;
            }
        }

        // =====================================================
        // RESUMEN
        // =====================================================

        /// <summary>
        /// Actualiza el pie de la pantalla.
        /// </summary>
        private void UpdateSummary()
        {
            if (_inventory == null)
            {
                TxtSummary.Text = "Sin datos";
                return;
            }

            int total = _allCategories.Sum(
                category => category.Components.Count);

            int visible = _categories.Sum(
                category => category.Components.Count);

            string searchInfo =
                string.IsNullOrWhiteSpace(TxtSearch.Text)
                    ? $"{total} componentes"
                    : $"{visible} coincidencias de {total} componentes";

            TxtSummary.Text =
                $"Equipo: {_inventory.ComputerName} | " +
                $"Análisis: {_inventory.ScanDate:dd/MM/yyyy HH:mm:ss} | " +
                $"{searchInfo} | " +
                $"Errores de consulta: {_inventory.Errors.Count}";
        }

        // =====================================================
        // MODELO DE CATEGORÍA
        // =====================================================

        /// <summary>
        /// Categoría del inventario.
        /// </summary>
        private sealed class InventoryCategory
        {
            public string Name { get; }

            public IconChar Icon { get; }

            public List<InventoryComponent> Components { get; }

            public int Count => Components.Count;

            public InventoryCategory(
                string name,
                IconChar icon,
                List<InventoryComponent> components)
            {
                Name = name;

                Icon = icon;

                Components = components;
            }
        }
    }
}