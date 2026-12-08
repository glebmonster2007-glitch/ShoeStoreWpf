using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace ShoeStoreWpf.Data
{
    public static class DatabaseConfig
    {
        private static string _currentDbPath = null;

        public static bool IsDatabaseSelected => !string.IsNullOrWhiteSpace(_currentDbPath) && File.Exists(_currentDbPath);

        public static string GetDatabasePath()
        {
            return _currentDbPath;
        }

        public static void SetDatabasePath(string newDbPath)
        {
            if (string.IsNullOrWhiteSpace(newDbPath))
                throw new ArgumentException("Путь к файлу базы данных не задан.");

            if (!File.Exists(newDbPath))
                throw new FileNotFoundException("Выбранный файл базы данных не найден.", newDbPath);

            _currentDbPath = newDbPath.Trim();
        }

        public static string GetConnectionString(string customDbPath = null)
        {
            string dbPath = string.IsNullOrWhiteSpace(customDbPath) ? _currentDbPath : customDbPath;
            if (string.IsNullOrWhiteSpace(dbPath))
                throw new InvalidOperationException("База данных не выбрана. Нажмите «Выбрать БД...» слева внизу.");

            string ext = Path.GetExtension(dbPath).ToLowerInvariant();
            if (ext == ".mdb")
            {
                return $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={dbPath};";
            }

            return $"Provider=Microsoft.ACE.OLEDB.16.0;Data Source={dbPath};Persist Security Info=False;";
        }
    }
}
