using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ShoeStoreWpf.Models;

namespace ShoeStoreWpf.Services
{
    public class InventoryService
    {
        public string ValidateSaleOrReturn(string operationType, int currentStock, int quantity, double unitPrice)
        {
            if (string.IsNullOrWhiteSpace(operationType))
                return "Выберите тип операции (Продажа или Возврат).";

            if (quantity <= 0)
                return "Количество пар должно быть больше нуля.";

            if (unitPrice < 0)
                return "Цена за пару не может быть отрицательной.";

            if (operationType == "Продажа" && currentStock < quantity)
                return $"Недостаточно товара на складе. Доступно: {currentStock} шт., запрошено: {quantity} шт.";

            return null;
        }

        public int CalculateNewStock(string operationType, int currentStock, int quantity)
        {
            if (operationType == "Возврат")
                return currentStock + quantity;

            return currentStock - quantity;
        }

        public string ValidateSupply(int quantity, double purchasePrice)
        {
            if (quantity <= 0)
                return "Количество поступающих пар должно быть больше нуля.";

            if (purchasePrice < 0)
                return "Закупочная цена не может быть отрицательной.";

            return null;
        }

        public List<SqlQueryPreset> GetSqlPresets()
        {
            return new List<SqlQueryPreset>
            {
                new SqlQueryPreset
                {
                    Title = "1. Каталог обуви и остатки по размерам",
                    Description = "Соединение Shoes, Brands, Categories и ShoeSizes с выводом артикула, размера, остатка и цены.",
                    SqlText = @"SELECT ss.SkuCode AS Артикул,
       b.BrandName AS Бренд,
       c.CategoryName AS Категория,
       s.ModelName AS Модель,
       s.Gender AS Пол,
       ss.SizeValue AS Размер,
       ss.StockQuantity AS Остаток,
       s.BasePrice AS Цена
FROM ((ShoeSizes ss
INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID)
INNER JOIN Brands b ON s.BrandID = b.BrandID)
INNER JOIN Categories c ON s.CategoryID = c.CategoryID
ORDER BY b.BrandName, s.ModelName, ss.SizeValue"
                },
                new SqlQueryPreset
                {
                    Title = "2. Сумма продаж по моделям обуви",
                    Description = "Агрегация выручки и количества проданных пар по моделям (только операции типа 'Продажа').",
                    SqlText = @"SELECT s.ModelName AS Модель,
       b.BrandName AS Бренд,
       SUM(si.Quantity) AS ПроданоПар,
       SUM(si.Quantity * si.UnitPrice) AS Выручка
FROM (((SaleItems si
INNER JOIN Sales sl ON si.SaleID = sl.SaleID)
INNER JOIN ShoeSizes ss ON si.SizeItemID = ss.SizeItemID)
INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID)
INNER JOIN Brands b ON s.BrandID = b.BrandID
WHERE sl.OperationType = 'Продажа'
GROUP BY s.ModelName, b.BrandName
ORDER BY SUM(si.Quantity * si.UnitPrice) DESC"
                },
                new SqlQueryPreset
                {
                    Title = "3. Поступления по поставщикам",
                    Description = "Сводка поставок: поставщик, город, количество строк поставок и объём закупленных пар.",
                    SqlText = @"SELECT sup.CompanyName AS Поставщик,
       sup.City AS Город,
       COUNT(spi.SupplyItemID) AS ПозицийВПоставках,
       SUM(spi.Quantity) AS ВсегоПар,
       SUM(spi.Quantity * spi.PurchasePrice) AS СуммаЗакупки
FROM ((Suppliers sup
INNER JOIN Supplies sp ON sup.SupplierID = sp.SupplierID)
INNER JOIN SupplyItems spi ON sp.SupplyID = spi.SupplyID)
GROUP BY sup.CompanyName, sup.City
ORDER BY SUM(spi.Quantity * spi.PurchasePrice) DESC"
                },
                new SqlQueryPreset
                {
                    Title = "4. Остатки на складе по категориям",
                    Description = "Группировка текущих остатков и стоимости склада по категориям обуви.",
                    SqlText = @"SELECT c.CategoryName AS Категория,
       c.Season AS Сезон,
       SUM(ss.StockQuantity) AS ОстатокПар,
       SUM(ss.StockQuantity * s.BasePrice) AS СтоимостьОстатков
FROM ((ShoeSizes ss
INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID)
INNER JOIN Categories c ON s.CategoryID = c.CategoryID)
GROUP BY c.CategoryName, c.Season
ORDER BY SUM(ss.StockQuantity) DESC"
                },
                new SqlQueryPreset
                {
                    Title = "5. Журнал продаж и возвратов",
                    Description = "Детальный список операций из Sales и SaleItems с датой, кассиром, моделью, размером и суммой.",
                    SqlText = @"SELECT sl.SaleID AS НомерОперации,
       sl.SaleDate AS Дата,
       sl.OperationType AS ТипОперации,
       sl.CashierName AS Кассир,
       s.ModelName AS Модель,
       ss.SizeValue AS Размер,
       si.Quantity AS Колво,
       si.UnitPrice AS ЦенаЗаПару,
       (si.Quantity * si.UnitPrice) AS Итого
FROM ((SaleItems si
INNER JOIN Sales sl ON si.SaleID = sl.SaleID)
INNER JOIN ShoeSizes ss ON si.SizeItemID = ss.SizeItemID)
INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID
ORDER BY sl.SaleDate DESC, sl.SaleID DESC"
                }
            };
        }
    }
}
