using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

using PCCare.Data.Database;
using PCCare.Data.Repositories;
using PCCare.Hardware.Models;

namespace PCCare.UI.Views
{
    public partial class HistoryView : UserControl
    {
        private readonly InventoryRepository _repository;

        private bool _isLoading;

        public HistoryView()
        {
            InitializeComponent();

            DatabaseManager database = new();

            _repository = new InventoryRepository(database);

            Loaded += HistoryView_Loaded;
        }

        private async void HistoryView_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            Loaded -= HistoryView_Loaded;

            await LoadHistoryAsync();
        }

        private async void BtnRefreshHistory_Click(
            object sender,
            RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        /// <summary>
        /// Carga los inventarios guardados.
        /// </summary>
        private async Task LoadHistoryAsync()
        {
            if (_isLoading)
                return;

            _isLoading = true;
            BtnRefreshHistory.IsEnabled = false;

            TxtHistoryStatus.Text = "Consultando SQLite...";

            try
            {
                List<InventoryRecord> records =
                    await _repository.GetInventoriesAsync();

                GridInventories.ItemsSource = records;

                TxtHistoryStatus.Text =
                    $"{records.Count} inventarios encontrados.";

                if (records.Count > 0)
                {
                    GridInventories.SelectedIndex = 0;
                }
                else
                {
                    LstHistoryComponents.ItemsSource = null;
                    GridHistoryProperties.ItemsSource = null;
                    TxtHistorySummary.Text = "No hay inventarios guardados.";
                }
            }
            catch (Exception ex)
            {
                TxtHistoryStatus.Text =
                    $"Error al cargar el historial: {ex.Message}";
            }
            finally
            {
                BtnRefreshHistory.IsEnabled = true;
                _isLoading = false;
            }
        }

        /// <summary>
        /// Recupera el inventario seleccionado.
        /// </summary>
        private async void GridInventories_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (GridInventories.SelectedItem is not InventoryRecord record)
            {
                LstHistoryComponents.ItemsSource = null;
                GridHistoryProperties.ItemsSource = null;
                return;
            }

            long selectedId = record.InventoryId;

            LstHistoryComponents.ItemsSource = null;
            GridHistoryProperties.ItemsSource = null;

            try
            {
                HardwareInventory? inventory =
                    await _repository.GetInventoryAsync(selectedId);

                // Evitamos mostrar un resultado antiguo
                // si el usuario ha cambiado de selección.
                if ((GridInventories.SelectedItem as InventoryRecord)?
                    .InventoryId != selectedId)
                {
                    return;
                }

                if (inventory == null)
                {
                    TxtHistoryStatus.Text =
                        "No se ha encontrado el inventario seleccionado.";
                    return;
                }

                List<InventoryComponent> components =
                    GetAllComponents(inventory);

                LstHistoryComponents.ItemsSource = components;

                if (components.Count > 0)
                    LstHistoryComponents.SelectedIndex = 0;

                TxtHistorySummary.Text =
                    $"Inventario #{selectedId} | " +
                    $"{components.Count} componentes | " +
                    $"{inventory.ScanDate:dd/MM/yyyy HH:mm:ss}";

                TxtHistoryStatus.Text =
                    $"Inventario #{selectedId} recuperado correctamente.";
            }
            catch (Exception ex)
            {
                TxtHistoryStatus.Text =
                    $"Error al recuperar el inventario: {ex.Message}";
            }
        }

        /// <summary>
        /// Muestra las propiedades del componente.
        /// </summary>
        private void LstHistoryComponents_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (LstHistoryComponents.SelectedItem is InventoryComponent component)
            {
                GridHistoryProperties.ItemsSource = component.Properties;
            }
            else
            {
                GridHistoryProperties.ItemsSource = null;
            }
        }

        /// <summary>
        /// Agrupa los componentes del inventario histórico.
        /// </summary>
        private static List<InventoryComponent> GetAllComponents(
            HardwareInventory inventory)
        {
            return inventory.OperatingSystem
                .Concat(inventory.Processors)
                .Concat(inventory.Motherboards)
                .Concat(inventory.Bios)
                .Concat(inventory.MemoryModules)
                .Concat(inventory.GraphicsCards)
                .Concat(inventory.Disks)
                .Concat(inventory.NetworkAdapters)
                .Concat(inventory.Drivers)
                .ToList();
        }
    }
}