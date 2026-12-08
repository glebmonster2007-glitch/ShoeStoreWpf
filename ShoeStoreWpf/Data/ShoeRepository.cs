using ShoeStoreWpf.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStoreWpf.Data
{
    public class ShoeRepository
    {
        private OleDbConnection CreateConnection()
        {
            return new OleDbConnection(DatabaseConfig.GetConnectionString());
        }

        public List<ShoeItemDto> GetCatalogItems(string searchText = "", int? brandId = null, int? categoryId = null, string gender = null)
        {
            var result = new List<ShoeItemDto>();

            string sql = @"
                SELECT ss.SizeItemID,
                       s.ShoeID,
                       ss.SkuCode,
                       s.ModelName,
                       b.BrandName,
                       c.CategoryName,
                       c.Season,
                       s.Gender,
                       ss.SizeValue,
                       ss.StockQuantity,
                       s.BasePrice
                FROM (((ShoeSizes ss
                INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID)
                INNER JOIN Brands b ON s.BrandID = b.BrandID)
                INNER JOIN Categories c ON s.CategoryID = c.CategoryID)
                WHERE 1=1";

            var parameters = new List<OleDbParameter>();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                sql += " AND (s.ModelName LIKE ? OR ss.SkuCode LIKE ? OR b.BrandName LIKE ?)";
                string pattern = "%" + searchText.Trim() + "%";
                parameters.Add(new OleDbParameter("@p1", pattern));
                parameters.Add(new OleDbParameter("@p2", pattern));
                parameters.Add(new OleDbParameter("@p3", pattern));
            }

            if (brandId.HasValue && brandId.Value > 0)
            {
                sql += " AND s.BrandID = ?";
                parameters.Add(new OleDbParameter("@p4", brandId.Value));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                sql += " AND s.CategoryID = ?";
                parameters.Add(new OleDbParameter("@p5", categoryId.Value));
            }

            if (!string.IsNullOrWhiteSpace(gender) && gender != "Все")
            {
                sql += " AND s.Gender = ?";
                parameters.Add(new OleDbParameter("@p6", gender));
            }

            sql += " ORDER BY b.BrandName, s.ModelName, ss.SizeValue";

            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand(sql, conn))
            {
                foreach (var p in parameters)
                {
                    cmd.Parameters.Add(p);
                }

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new ShoeItemDto
                        {
                            SizeItemID = Convert.ToInt32(reader["SizeItemID"]),
                            ShoeID = Convert.ToInt32(reader["ShoeID"]),
                            SkuCode = reader["SkuCode"]?.ToString(),
                            ModelName = reader["ModelName"]?.ToString(),
                            BrandName = reader["BrandName"]?.ToString(),
                            CategoryName = reader["CategoryName"]?.ToString(),
                            Season = reader["Season"]?.ToString(),
                            Gender = reader["Gender"]?.ToString(),
                            SizeValue = reader["SizeValue"] != DBNull.Value ? Convert.ToDouble(reader["SizeValue"]) : 0,
                            StockQuantity = reader["StockQuantity"] != DBNull.Value ? Convert.ToInt32(reader["StockQuantity"]) : 0,
                            BasePrice = reader["BasePrice"] != DBNull.Value ? Convert.ToDouble(reader["BasePrice"]) : 0
                        });
                    }
                }
            }

            return result;
        }

        public List<LookupItem> GetBrands()
        {
            var list = new List<LookupItem>();
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("SELECT BrandID, BrandName, Country FROM Brands ORDER BY BrandName", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LookupItem
                        {
                            Id = Convert.ToInt32(r["BrandID"]),
                            Name = r["BrandName"]?.ToString(),
                            ExtraInfo = r["Country"]?.ToString()
                        });
                    }
                }
            }
            return list;
        }

        public List<LookupItem> GetCategories()
        {
            var list = new List<LookupItem>();
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("SELECT CategoryID, CategoryName, Season FROM Categories ORDER BY CategoryName", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LookupItem
                        {
                            Id = Convert.ToInt32(r["CategoryID"]),
                            Name = r["CategoryName"]?.ToString(),
                            ExtraInfo = r["Season"]?.ToString()
                        });
                    }
                }
            }
            return list;
        }

        public List<LookupItem> GetSuppliers()
        {
            var list = new List<LookupItem>();
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("SELECT SupplierID, CompanyName, City FROM Suppliers ORDER BY CompanyName", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LookupItem
                        {
                            Id = Convert.ToInt32(r["SupplierID"]),
                            Name = r["CompanyName"]?.ToString(),
                            ExtraInfo = r["City"]?.ToString()
                        });
                    }
                }
            }
            return list;
        }

        public List<LookupItem> GetSizeItemsForLookup()
        {
            var list = new List<LookupItem>();
            string sql = @"
                SELECT ss.SizeItemID,
                       b.BrandName & ' ' & s.ModelName & ' (р.' & CStr(ss.SizeValue) & ', ост. ' & CStr(ss.StockQuantity) & ')' AS DisplayText
                FROM ((ShoeSizes ss
                INNER JOIN Shoes s ON ss.ShoeID = s.ShoeID)
                INNER JOIN Brands b ON s.BrandID = b.BrandID)
                ORDER BY b.BrandName, s.ModelName, ss.SizeValue";

            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand(sql, conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LookupItem
                        {
                            Id = Convert.ToInt32(r["SizeItemID"]),
                            Name = r["DisplayText"]?.ToString()
                        });
                    }
                }
            }
            return list;
        }

        public int GetCurrentStock(int sizeItemId)
        {
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("SELECT StockQuantity FROM ShoeSizes WHERE SizeItemID = ?", conn))
            {
                cmd.Parameters.Add(new OleDbParameter("@id", sizeItemId));
                conn.Open();
                object val = cmd.ExecuteScalar();
                return (val != null && val != DBNull.Value) ? Convert.ToInt32(val) : 0;
            }
        }

        public void AddBrand(string name, string country)
        {
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("INSERT INTO Brands (BrandName, Country) VALUES (?, ?)", conn))
            {
                cmd.Parameters.Add(new OleDbParameter("@name", name.Trim()));
                cmd.Parameters.Add(new OleDbParameter("@country", (country ?? "").Trim()));
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void AddCategory(string name, string season)
        {
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("INSERT INTO Categories (CategoryName, Season) VALUES (?, ?)", conn))
            {
                cmd.Parameters.Add(new OleDbParameter("@name", name.Trim()));
                cmd.Parameters.Add(new OleDbParameter("@season", (season ?? "").Trim()));
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void AddSupplier(string companyName, string phone, string city)
        {
            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand("INSERT INTO Suppliers (CompanyName, Phone, City) VALUES (?, ?, ?)", conn))
            {
                cmd.Parameters.Add(new OleDbParameter("@company", companyName.Trim()));
                cmd.Parameters.Add(new OleDbParameter("@phone", (phone ?? "").Trim()));
                cmd.Parameters.Add(new OleDbParameter("@city", (city ?? "").Trim()));
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void AddShoeAndSize(string modelName, int brandId, int categoryId, string gender, double basePrice, double sizeValue, int stockQuantity, string skuCode)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int shoeId;
                        using (var cmdShoe = new OleDbCommand(
                            "INSERT INTO Shoes (ModelName, BrandID, CategoryID, Gender, BasePrice) VALUES (?, ?, ?, ?, ?)",
                            conn, tx))
                        {
                            cmdShoe.Parameters.Add(new OleDbParameter("@model", modelName.Trim()));
                            cmdShoe.Parameters.Add(new OleDbParameter("@brand", brandId));
                            cmdShoe.Parameters.Add(new OleDbParameter("@cat", categoryId));
                            cmdShoe.Parameters.Add(new OleDbParameter("@gender", gender.Trim()));
                            cmdShoe.Parameters.Add(new OleDbParameter("@price", basePrice));
                            cmdShoe.ExecuteNonQuery();
                        }

                        using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", conn, tx))
                        {
                            shoeId = Convert.ToInt32(cmdId.ExecuteScalar());
                        }

                        using (var cmdSize = new OleDbCommand(
                            "INSERT INTO ShoeSizes (ShoeID, SizeValue, StockQuantity, SkuCode) VALUES (?, ?, ?, ?)",
                            conn, tx))
                        {
                            cmdSize.Parameters.Add(new OleDbParameter("@shoeId", shoeId));
                            cmdSize.Parameters.Add(new OleDbParameter("@size", sizeValue));
                            cmdSize.Parameters.Add(new OleDbParameter("@stock", stockQuantity));
                            cmdSize.Parameters.Add(new OleDbParameter("@sku", skuCode.Trim()));
                            cmdSize.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void RecordSupply(int supplierId, DateTime supplyDate, int sizeItemId, int quantity, double purchasePrice)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        using (var cmdSupply = new OleDbCommand(
                            "INSERT INTO Supplies (SupplierID, SupplyDate) VALUES (?, ?)",
                            conn, tx))
                        {
                            cmdSupply.Parameters.Add("@supId", OleDbType.Integer).Value = supplierId;
                            cmdSupply.Parameters.Add("@dt", OleDbType.Date).Value = supplyDate.Date;
                            cmdSupply.ExecuteNonQuery();
                        }

                        int supplyId;
                        using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", conn, tx))
                        {
                            supplyId = Convert.ToInt32(cmdId.ExecuteScalar());
                        }

                        using (var cmdItem = new OleDbCommand(
                            "INSERT INTO SupplyItems (SupplyID, SizeItemID, Quantity, PurchasePrice) VALUES (?, ?, ?, ?)",
                            conn, tx))
                        {
                            cmdItem.Parameters.Add("@supplyId", OleDbType.Integer).Value = supplyId;
                            cmdItem.Parameters.Add("@sizeId", OleDbType.Integer).Value = sizeItemId;
                            cmdItem.Parameters.Add("@qty", OleDbType.Integer).Value = quantity;
                            cmdItem.Parameters.Add("@price", OleDbType.Single).Value = Convert.ToSingle(purchasePrice);
                            cmdItem.ExecuteNonQuery();
                        }

                        using (var cmdStock = new OleDbCommand(
                            "UPDATE ShoeSizes SET StockQuantity = StockQuantity + ? WHERE SizeItemID = ?",
                            conn, tx))
                        {
                            cmdStock.Parameters.Add("@qty", OleDbType.Integer).Value = quantity;
                            cmdStock.Parameters.Add("@sizeId", OleDbType.Integer).Value = sizeItemId;
                            int affected = cmdStock.ExecuteNonQuery();
                            if (affected == 0)
                                throw new InvalidOperationException("Не найдена позиция размера для обновления остатка.");
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void RecordSaleOrReturn(string operationType, string cashierName, DateTime saleDate, int sizeItemId, int quantity, double unitPrice)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int currentStock;
                        using (var cmdCheck = new OleDbCommand(
                            "SELECT StockQuantity FROM ShoeSizes WHERE SizeItemID = ?",
                            conn, tx))
                        {
                            cmdCheck.Parameters.Add("@sizeId", OleDbType.Integer).Value = sizeItemId;
                            object val = cmdCheck.ExecuteScalar();
                            currentStock = (val != null && val != DBNull.Value) ? Convert.ToInt32(val) : 0;
                        }

                        bool isReturn = string.Equals(operationType?.Trim(), "Возврат", StringComparison.OrdinalIgnoreCase);
                        if (!isReturn && currentStock < quantity)
                        {
                            throw new InvalidOperationException($"Недостаточно товара на складе (остаток: {currentStock} шт.).");
                        }

                        using (var cmdSale = new OleDbCommand(
                            "INSERT INTO Sales (SaleDate, CashierName, OperationType) VALUES (?, ?, ?)",
                            conn, tx))
                        {
                            cmdSale.Parameters.Add("@dt", OleDbType.Date).Value = saleDate.Date;
                            cmdSale.Parameters.Add("@cashier", OleDbType.VarWChar).Value = string.IsNullOrWhiteSpace(cashierName) ? "Кассир" : cashierName.Trim();
                            cmdSale.Parameters.Add("@opType", OleDbType.VarWChar).Value = isReturn ? "Возврат" : "Продажа";
                            cmdSale.ExecuteNonQuery();
                        }

                        int saleId;
                        using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", conn, tx))
                        {
                            saleId = Convert.ToInt32(cmdId.ExecuteScalar());
                        }

                        using (var cmdItem = new OleDbCommand(
                            "INSERT INTO SaleItems (SaleID, SizeItemID, Quantity, UnitPrice) VALUES (?, ?, ?, ?)",
                            conn, tx))
                        {
                            cmdItem.Parameters.Add("@saleId", OleDbType.Integer).Value = saleId;
                            cmdItem.Parameters.Add("@sizeId", OleDbType.Integer).Value = sizeItemId;
                            cmdItem.Parameters.Add("@qty", OleDbType.Integer).Value = quantity;
                            cmdItem.Parameters.Add("@price", OleDbType.Single).Value = Convert.ToSingle(unitPrice);
                            cmdItem.ExecuteNonQuery();
                        }

                        int delta = isReturn ? quantity : -quantity;
                        using (var cmdStock = new OleDbCommand(
                            "UPDATE ShoeSizes SET StockQuantity = StockQuantity + ? WHERE SizeItemID = ?",
                            conn, tx))
                        {
                            cmdStock.Parameters.Add("@delta", OleDbType.Integer).Value = delta;
                            cmdStock.Parameters.Add("@sizeId", OleDbType.Integer).Value = sizeItemId;
                            int affected = cmdStock.ExecuteNonQuery();
                            if (affected == 0)
                                throw new InvalidOperationException("Не найдена позиция размера для обновления остатка.");
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable ExecuteSelectQuery(string sqlText)
        {
            if (string.IsNullOrWhiteSpace(sqlText))
                throw new ArgumentException("SQL-запрос не может быть пустым.");

            string trimmed = sqlText.TrimStart().ToUpperInvariant();
            if (!trimmed.StartsWith("SELECT"))
                throw new InvalidOperationException("В модуле SQL-аналитики разрешены только запросы SELECT.");

            using (var conn = CreateConnection())
            using (var cmd = new OleDbCommand(sqlText, conn))
            using (var adapter = new OleDbDataAdapter(cmd))
            {
                var dt = new DataTable();
                conn.Open();
                adapter.Fill(dt);
                return dt;
            }
        }
        public void ValidateDatabaseSchema(string dbPath)
        {
            if (!File.Exists(dbPath))
                throw new FileNotFoundException("Файл базы данных не существует.", dbPath);

            string ext = Path.GetExtension(dbPath).ToLowerInvariant();
            if (ext != ".accdb" && ext != ".mdb")
                throw new InvalidOperationException("Поддерживаются только файлы баз данных MS Access (.accdb или .mdb).");

            string[] requiredTables =
            {
                "Brands", "Categories", "Shoes", "ShoeSizes",
                "Suppliers", "Supplies", "SupplyItems", "Sales", "SaleItems"
            };

            using (var conn = new OleDbConnection(DatabaseConfig.GetConnectionString(dbPath)))
            {
                conn.Open();
                DataTable schemaTables = conn.GetSchema("Tables");

                var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow row in schemaTables.Rows)
                {
                    string tableType = row["TABLE_TYPE"]?.ToString();
                    string tableName = row["TABLE_NAME"]?.ToString();
                    if (string.Equals(tableType, "TABLE", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(tableName))
                    {
                        existingTables.Add(tableName);
                    }
                }

                foreach (string table in requiredTables)
                {
                    if (!existingTables.Contains(table))
                    {
                        throw new InvalidOperationException($"В выбранной БД отсутствует обязательная таблица «{table}».");
                    }
                }

                using (var cmdCheck = new OleDbCommand(
                    "SELECT TOP 1 SizeItemID, ShoeID, SizeValue, StockQuantity, SkuCode FROM ShoeSizes", conn))
                {
                    using (var reader = cmdCheck.ExecuteReader())
                    {
                    }
                }
            }
        }
        public bool HasRelatedOperations(int sizeItemId)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var cmd1 = new OleDbCommand("SELECT COUNT(*) FROM SupplyItems WHERE SizeItemID = ?", conn))
                {
                    cmd1.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                    if (Convert.ToInt32(cmd1.ExecuteScalar()) > 0)
                        return true;
                }

                using (var cmd2 = new OleDbCommand("SELECT COUNT(*) FROM SaleItems WHERE SizeItemID = ?", conn))
                {
                    cmd2.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                    if (Convert.ToInt32(cmd2.ExecuteScalar()) > 0)
                        return true;
                }

                return false;
            }
        }

        public void DeleteSizeItem(int sizeItemId, bool cascadeHistory)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    try
                    {
                        int shoeId;
                        using (var cmdGetShoe = new OleDbCommand(
                            "SELECT ShoeID FROM ShoeSizes WHERE SizeItemID = ?", conn, tx))
                        {
                            cmdGetShoe.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                            object val = cmdGetShoe.ExecuteScalar();
                            if (val == null || val == DBNull.Value)
                                throw new InvalidOperationException("Выбранная запись уже удалена или не найдена.");
                            shoeId = Convert.ToInt32(val);
                        }

                        if (cascadeHistory)
                        {
                            using (var cmdDelSupplyItems = new OleDbCommand(
                                "DELETE FROM SupplyItems WHERE SizeItemID = ?", conn, tx))
                            {
                                cmdDelSupplyItems.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                                cmdDelSupplyItems.ExecuteNonQuery();
                            }

                            using (var cmdDelSaleItems = new OleDbCommand(
                                "DELETE FROM SaleItems WHERE SizeItemID = ?", conn, tx))
                            {
                                cmdDelSaleItems.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                                cmdDelSaleItems.ExecuteNonQuery();
                            }
                        }

                        using (var cmdDel = new OleDbCommand(
                            "DELETE FROM ShoeSizes WHERE SizeItemID = ?", conn, tx))
                        {
                            cmdDel.Parameters.Add("@id", OleDbType.Integer).Value = sizeItemId;
                            cmdDel.ExecuteNonQuery();
                        }

                        int remainingSizes;
                        using (var cmdCount = new OleDbCommand(
                            "SELECT COUNT(*) FROM ShoeSizes WHERE ShoeID = ?", conn, tx))
                        {
                            cmdCount.Parameters.Add("@shoeId", OleDbType.Integer).Value = shoeId;
                            remainingSizes = Convert.ToInt32(cmdCount.ExecuteScalar());
                        }

                        if (remainingSizes == 0)
                        {
                            using (var cmdDelShoe = new OleDbCommand(
                                "DELETE FROM Shoes WHERE ShoeID = ?", conn, tx))
                            {
                                cmdDelShoe.Parameters.Add("@shoeId", OleDbType.Integer).Value = shoeId;
                                cmdDelShoe.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }
                    catch (OleDbException ex)
                    {
                        tx.Rollback();
                        throw new InvalidOperationException(
                            "Не удалось удалить запись из-за ограничений целостности данных.", ex);
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
