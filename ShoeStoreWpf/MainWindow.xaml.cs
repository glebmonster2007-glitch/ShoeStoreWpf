using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Data;
using System.Globalization;
using ShoeStoreWpf.Data;
using ShoeStoreWpf.Models;
using ShoeStoreWpf.Services;
using Microsoft.Win32;

namespace ShoeStoreWpf
{
    public partial class MainWindow : Window
    {
        private readonly ShoeRepository _repository = new ShoeRepository();
        private readonly InventoryService _service = new InventoryService();
        private bool _isLoadingLookups = false;

        public MainWindow()
        {
            InitializeComponent();
            TxtDbStatus.Text = "Не выбрана (нажмите кнопку ниже)";
            DpSupplyDate.SelectedDate = DateTime.Today;
            DpSaleDate.SelectedDate = DateTime.Today;

            LoadSqlPresets();
            SetActiveSection("Catalog");
            SetStatus("Выберите файл базы данных MS Access (.accdb / .mdb) через кнопку «Выбрать БД...».");
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender == BtnNavCatalog)
                SetActiveSection("Catalog");
            else if (sender == BtnNavOperations)
                SetActiveSection("Operations");
            else if (sender == BtnNavSql)
                SetActiveSection("Sql");
            else if (sender == BtnNavDictionaries)
                SetActiveSection("Dictionaries");
        }

        private void SetActiveSection(string section)
        {
            PanelCatalog.Visibility = section == "Catalog" ? Visibility.Visible : Visibility.Collapsed;
            PanelOperations.Visibility = section == "Operations" ? Visibility.Visible : Visibility.Collapsed;
            PanelSql.Visibility = section == "Sql" ? Visibility.Visible : Visibility.Collapsed;
            PanelDictionaries.Visibility = section == "Dictionaries" ? Visibility.Visible : Visibility.Collapsed;

            if (section == "Catalog")
            {
                TxtSectionTitle.Text = "Каталог и остатки";
                if (DatabaseConfig.IsDatabaseSelected) LoadCatalog();
            }
            else if (section == "Operations")
            {
                TxtSectionTitle.Text = "Поступление и продажи";
                if (DatabaseConfig.IsDatabaseSelected) LoadLookups();
            }
            if (section == "Catalog")
            {
                TxtSectionTitle.Text = "Каталог и остатки";
                LoadCatalog();
            }
            else if (section == "Operations")
            {
                TxtSectionTitle.Text = "Поступление и продажи";
                LoadLookups();
            }
            else if (section == "Sql")
            {
                TxtSectionTitle.Text = "Аналитика и SQL-запросы";
            }
            else if (section == "Dictionaries")
            {
                TxtSectionTitle.Text = "Справочники";
            }
        }

        private void BtnRefreshAll_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadLookups();
                LoadCatalog();
                SetStatus("Данные успешно обновлены из базы ShoeShop.accdb.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка обновления данных", ex);
            }
        }

        private void LoadLookups()
        {
            try
            {
                _isLoadingLookups = true;

                int? prevFilterBrand = CmbFilterBrand.SelectedValue as int?;
                int? prevFilterCat = CmbFilterCategory.SelectedValue as int?;
                int? prevNewBrand = CmbNewBrand.SelectedValue as int?;
                int? prevNewCat = CmbNewCategory.SelectedValue as int?;
                int? prevSupplier = CmbSupplySupplier.SelectedValue as int?;
                int? prevSupplySize = CmbSupplySizeItem.SelectedValue as int?;
                int? prevSaleSize = CmbSaleSizeItem.SelectedValue as int?;

                List<LookupItem> brands = _repository.GetBrands();
                List<LookupItem> categories = _repository.GetCategories();
                List<LookupItem> suppliers = _repository.GetSuppliers();
                List<LookupItem> sizeItems = _repository.GetSizeItemsForLookup();

                var filterBrands = new List<LookupItem> { new LookupItem { Id = 0, Name = "Все бренды" } };
                filterBrands.AddRange(brands);
                CmbFilterBrand.ItemsSource = filterBrands;
                CmbFilterBrand.SelectedValue = prevFilterBrand ?? 0;

                var filterCategories = new List<LookupItem> { new LookupItem { Id = 0, Name = "Все категории" } };
                filterCategories.AddRange(categories);
                CmbFilterCategory.ItemsSource = filterCategories;
                CmbFilterCategory.SelectedValue = prevFilterCat ?? 0;

                CmbNewBrand.ItemsSource = brands;
                if (prevNewBrand.HasValue) CmbNewBrand.SelectedValue = prevNewBrand.Value;
                else if (brands.Count > 0) CmbNewBrand.SelectedIndex = 0;

                CmbNewCategory.ItemsSource = categories;
                if (prevNewCat.HasValue) CmbNewCategory.SelectedValue = prevNewCat.Value;
                else if (categories.Count > 0) CmbNewCategory.SelectedIndex = 0;

                CmbSupplySupplier.ItemsSource = suppliers;
                if (prevSupplier.HasValue) CmbSupplySupplier.SelectedValue = prevSupplier.Value;
                else if (suppliers.Count > 0) CmbSupplySupplier.SelectedIndex = 0;

                CmbSupplySizeItem.ItemsSource = sizeItems;
                if (prevSupplySize.HasValue) CmbSupplySizeItem.SelectedValue = prevSupplySize.Value;
                else if (sizeItems.Count > 0) CmbSupplySizeItem.SelectedIndex = 0;

                CmbSaleSizeItem.ItemsSource = sizeItems;
                if (prevSaleSize.HasValue) CmbSaleSizeItem.SelectedValue = prevSaleSize.Value;
                else if (sizeItems.Count > 0) CmbSaleSizeItem.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ShowError("Ошибка загрузки справочников", ex);
            }
            finally
            {
                _isLoadingLookups = false;
            }
        }

        private void LoadCatalog()
        {
            try
            {
                string search = TxtSearch?.Text ?? "";
                int? brandId = (CmbFilterBrand?.SelectedValue is int bId && bId > 0) ? bId : (int?)null;
                int? categoryId = (CmbFilterCategory?.SelectedValue is int cId && cId > 0) ? cId : (int?)null;
                string gender = (CmbFilterGender?.SelectedItem as ComboBoxItem)?.Content?.ToString();

                List<ShoeItemDto> items = _repository.GetCatalogItems(search, brandId, categoryId, gender);
                GridCatalog.ItemsSource = items;
                SetStatus($"Загружено позиций в каталоге: {items.Count}.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка загрузки каталога", ex);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!_isLoadingLookups && IsLoaded)
            {
                LoadCatalog();
            }
        }

        private void BtnResetFilters_Click(object sender, RoutedEventArgs e)
        {
            _isLoadingLookups = true;
            TxtSearch.Text = "";
            if (CmbFilterBrand.Items.Count > 0) CmbFilterBrand.SelectedIndex = 0;
            if (CmbFilterCategory.Items.Count > 0) CmbFilterCategory.SelectedIndex = 0;
            CmbFilterGender.SelectedIndex = 0;
            _isLoadingLookups = false;

            LoadCatalog();
        }

        private void BtnAddShoeItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TxtNewModelName.Text))
                    throw new ArgumentException("Введите название модели обуви.");
                if (!(CmbNewBrand.SelectedValue is int brandId) || brandId <= 0)
                    throw new ArgumentException("Выберите бренд.");
                if (!(CmbNewCategory.SelectedValue is int categoryId) || categoryId <= 0)
                    throw new ArgumentException("Выберите категорию.");
                if (string.IsNullOrWhiteSpace(TxtNewSkuCode.Text))
                    throw new ArgumentException("Введите артикул (SKU).");

                double price = ParseDouble(TxtNewBasePrice.Text, "Базовая цена");
                double size = ParseDouble(TxtNewSizeValue.Text, "Размер");
                int stock = ParseInt(TxtNewStockQty.Text, "Остаток");
                string gender = (CmbNewGender.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Унисекс";

                _repository.AddShoeAndSize(TxtNewModelName.Text, brandId, categoryId, gender, price, size, stock, TxtNewSkuCode.Text);

                TxtNewModelName.Text = "";
                LoadLookups();
                LoadCatalog();
                SetStatus("Новая модель и размерная позиция успешно добавлены в базу данных.");
            }
            catch (Exception ex)
            {
                ShowError("Не удалось добавить позицию", ex);
            }
        }

        private void BtnRecordSupply_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!(CmbSupplySupplier.SelectedValue is int supplierId) || supplierId <= 0)
                    throw new ArgumentException("Выберите поставщика.");
                if (!(CmbSupplySizeItem.SelectedValue is int sizeItemId) || sizeItemId <= 0)
                    throw new ArgumentException("Выберите модель и размер.");

                DateTime supplyDate = DpSupplyDate.SelectedDate ?? DateTime.Today;
                int qty = ParseInt(TxtSupplyQty.Text, "Количество");
                double purchasePrice = ParseDouble(TxtSupplyPrice.Text, "Закупочная цена");

                string validationError = _service.ValidateSupply(qty, purchasePrice);
                if (validationError != null)
                    throw new ArgumentException(validationError);

                _repository.RecordSupply(supplierId, supplyDate, sizeItemId, qty, purchasePrice);

                LoadLookups();
                LoadCatalog();
                SetStatus($"Поступление проведено: +{qty} пар добавлено на склад.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при проведении поступления", ex);
            }
        }

        private void BtnRecordSale_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string opType = (CmbSaleOperationType.SelectedItem as ComboBoxItem)?.Content?.ToString();
                if (!(CmbSaleSizeItem.SelectedValue is int sizeItemId) || sizeItemId <= 0)
                    throw new ArgumentException("Выберите модель и размер.");

                DateTime saleDate = DpSaleDate.SelectedDate ?? DateTime.Today;
                string cashier = TxtSaleCashier.Text;
                int qty = ParseInt(TxtSaleQty.Text, "Количество");
                double unitPrice = ParseDouble(TxtSalePrice.Text, "Цена за пару");

                int currentStock = _repository.GetCurrentStock(sizeItemId);
                string validationError = _service.ValidateSaleOrReturn(opType, currentStock, qty, unitPrice);
                if (validationError != null)
                    throw new ArgumentException(validationError);

                _repository.RecordSaleOrReturn(opType, cashier, saleDate, sizeItemId, qty, unitPrice);

                LoadLookups();
                LoadCatalog();
                SetStatus($"Операция «{opType}» успешно проведена ({qty} пар).");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при проведении операции", ex);
            }
        }

        private void LoadSqlPresets()
        {
            List<SqlQueryPreset> presets = _service.GetSqlPresets();
            CmbSqlPresets.ItemsSource = presets;
            if (presets.Count > 0)
            {
                CmbSqlPresets.SelectedIndex = 0;
            }
        }

        private void CmbSqlPresets_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbSqlPresets.SelectedItem is SqlQueryPreset preset)
            {
                TxtSqlDescription.Text = preset.Description;
                TxtSqlEditor.Text = preset.SqlText;
            }
        }

        private void BtnRunSql_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DataTable dt = _repository.ExecuteSelectQuery(TxtSqlEditor.Text);
                GridSqlResult.ItemsSource = dt.DefaultView;
                SetStatus($"Запрос выполнен успешно. Возвращено строк: {dt.Rows.Count}.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка выполнения SQL-запроса", ex);
            }
        }

        private void BtnAddBrand_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TxtBrandName.Text))
                    throw new ArgumentException("Введите название бренда.");

                _repository.AddBrand(TxtBrandName.Text, TxtBrandCountry.Text);
                TxtBrandName.Text = "";
                TxtBrandCountry.Text = "";
                LoadLookups();
                SetStatus("Бренд добавлен в справочник.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка добавления бренда", ex);
            }
        }

        private void BtnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TxtCategoryName.Text))
                    throw new ArgumentException("Введите название категории.");

                _repository.AddCategory(TxtCategoryName.Text, TxtCategorySeason.Text);
                TxtCategoryName.Text = "";
                LoadLookups();
                SetStatus("Категория добавлена в справочник.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка добавления категории", ex);
            }
        }

        private void BtnAddSupplier_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TxtSupplierCompany.Text))
                    throw new ArgumentException("Введите название компании поставщика.");

                _repository.AddSupplier(TxtSupplierCompany.Text, TxtSupplierPhone.Text, TxtSupplierCity.Text);
                TxtSupplierCompany.Text = "";
                TxtSupplierPhone.Text = "";
                TxtSupplierCity.Text = "";
                LoadLookups();
                SetStatus("Поставщик добавлен в справочник.");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка добавления поставщика", ex);
            }
        }

        private static int ParseInt(string input, string fieldName)
        {
            if (!int.TryParse(input?.Trim(), out int value))
                throw new ArgumentException($"Поле «{fieldName}» должно содержать целое число.");
            return value;
        }

        private static double ParseDouble(string input, string fieldName)
        {
            string normalized = (input ?? "").Trim().Replace(',', '.');
            if (!double.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
                throw new ArgumentException($"Поле «{fieldName}» должно содержать число.");
            return value;
        }

        private void SetStatus(string text)
        {
            TxtStatusBar.Text = $"{DateTime.Now:HH:mm:ss} — {text}";
        }

        private void ShowError(string title, Exception ex)
        {
            SetStatus($"Ошибка: {ex.Message}");
            MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void BtnSelectDatabase_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Выберите файл базы данных MS Access",
                    Filter = "Базы данных MS Access (*.accdb;*.mdb)|*.accdb;*.mdb|Все файлы (*.*)|*.*",
                    CheckFileExists = true
                };

                if (dialog.ShowDialog() == true)
                {
                    string selectedPath = dialog.FileName;
                    _repository.ValidateDatabaseSchema(selectedPath);
                    DatabaseConfig.SetDatabasePath(selectedPath);
                    TxtDbStatus.Text = selectedPath;

                    LoadLookups();
                    LoadCatalog();
                    SetStatus($"Подключена база данных: {selectedPath}");
                }
            }
            catch (Exception ex)
            {
                ShowError("Некорректная или недоступная база данных", ex);
            }
        }

        private void BtnDeleteSelectedItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!DatabaseConfig.IsDatabaseSelected)
                {
                    MessageBox.Show("Сначала выберите файл базы данных через кнопку «Выбрать БД...».", "БД не выбрана", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (!(GridCatalog.SelectedItem is ShoeItemDto selectedItem))
                {
                    MessageBox.Show("Выберите строку в таблице каталога, которую нужно удалить.", "Строка не выбрана", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                bool hasHistory = _repository.HasRelatedOperations(selectedItem.SizeItemID);
                string prompt = hasHistory
                    ? $"На позицию «{selectedItem.BrandName} {selectedItem.ModelName}» (размер {selectedItem.SizeValue}) ссылаются записи поступлений или продаж.\n\nУдалить эту позицию вместе со связанными строками истории?"
                    : $"Удалить позицию «{selectedItem.BrandName} {selectedItem.ModelName}» (размер {selectedItem.SizeValue}, артикул {selectedItem.SkuCode})?";

                MessageBoxResult confirm = MessageBox.Show(
                    prompt,
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    hasHistory ? MessageBoxImage.Warning : MessageBoxImage.Question);

                if (confirm != MessageBoxResult.Yes)
                    return;

                _repository.DeleteSizeItem(selectedItem.SizeItemID, hasHistory);
                LoadLookups();
                LoadCatalog();
                SetStatus($"Удалена позиция «{selectedItem.SkuCode}».");
            }
            catch (Exception ex)
            {
                ShowError("Ошибка удаления записи", ex);
            }
        }
    }
}
