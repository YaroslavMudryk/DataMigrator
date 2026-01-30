using System.Collections.Generic;

namespace DataMigrator.Web.Services;

public class ResourceService
{
    private string _currentLanguage = "en";
    
    private readonly Dictionary<string, Dictionary<string, string>> _translations = new()
    {
        {
            "en", new Dictionary<string, string>
            {
                // Page titles and headings
                { "NewMigration", "New Migration" },
                { "CreateNewMigration", "Create New Migration" },
                { "MigrationHistory", "Migration History" },
                { "Home", "Home" },
                
                // Step labels
                { "Step1_Database", "Database Configuration" },
                { "Step2_GoogleSheets", "Google Sheets" },
                { "Step3_Columns", "Column Mapping" },
                { "Step4_Review", "Review & Migrate" },
                
                // Database configuration
                { "DatabaseType", "Database Type" },
                { "SelectDatabaseType", "Select Database Type" },
                { "PostgreSQL", "PostgreSQL" },
                { "SqlServer", "SQL Server" },
                { "ConnectionString", "Connection String" },
                { "EnterConnectionString", "Enter your database connection string" },
                { "TestConnection", "Test Connection" },
                { "ConnectionSuccessful", "Connection successful!" },
                { "ConnectionFailed", "Connection failed. Please check your connection string." },
                { "TargetTable", "Target Table" },
                { "SelectTable", "Select a table" },
                { "CreateNewTable", "Create New Table" },
                { "CreateNewTableName", "New Table Name" },
                
                // Google Sheets
                { "GoogleSheets", "Google Sheets" },
                { "SpreadsheetId", "Spreadsheet ID" },
                { "EnterSpreadsheetId", "Enter the Spreadsheet ID from your Google Sheet URL" },
                { "SheetName", "Sheet Name" },
                { "SelectSheet", "Select a sheet from the spreadsheet" },
                { "LoadSheets", "Load Sheets" },
                { "Loading", "Loading..." },
                { "Preview", "Preview" },
                { "NoPreviewData", "No preview data available" },
                
                // Column mapping
                { "SelectColumns", "Select Columns" },
                { "ColumnName", "Column Name" },
                { "DataType", "Data Type" },
                { "TargetColumnName", "Target Column Name" },
                { "MapToExisting", "Map to Existing Column" },
                { "SampleValue", "Sample Value" },
                { "SelectAll", "Select All" },
                { "DeselectAll", "Deselect All" },
                
                // Data types
                { "DataType_Text", "Text" },
                { "DataType_Integer", "Integer" },
                { "DataType_BigInteger", "Big Integer" },
                { "DataType_Decimal", "Decimal" },
                { "DataType_Boolean", "Boolean" },
                { "DataType_DateTime", "DateTime" },
                { "DataType_Date", "Date" },
                { "DataType_Time", "Time" },
                { "DataType_Json", "JSON" },
                
                // Review and migration
                { "ReviewSettings", "Review Settings" },
                { "StartMigration", "Start Migration" },
                { "Cancel", "Cancel" },
                { "Migrating", "Migrating..." },
                { "Complete", "Complete" },
                { "MigrationCompleted", "Migration Completed Successfully" },
                { "MigrationFailed", "Migration Failed" },
                { "RecordsMigrated", "Records Migrated" },
                { "TotalRecords", "Total Records" },
                { "FetchTime", "Fetch Time" },
                { "InsertTime", "Insert Time" },
                { "TotalTime", "Total Time" },
                { "Duration", "Duration" },
                { "Error", "Error" },
                { "Details", "Details" },
                
                // Migration history
                { "Status", "Status" },
                { "CreatedAt", "Created" },
                { "CompletedAt", "Completed" },
                { "StartedAt", "Started" },
                { "Actions", "Actions" },
                { "View", "View" },
                { "Delete", "Delete" },
                { "Rollback", "Rollback" },
                { "DeleteConfirm", "Are you sure you want to delete this migration?" },
                { "RollbackConfirm", "Are you sure you want to rollback this migration?" },
                
                // Status badges
                { "Status_Pending", "Pending" },
                { "Status_InProgress", "In Progress" },
                { "Status_Completed", "Completed" },
                { "Status_Failed", "Failed" },
                
                // General actions
                { "Next", "Next" },
                { "Previous", "Previous" },
                { "Finish", "Finish" },
                { "Continue", "Continue" },
                { "Save", "Save" },
                { "Submit", "Submit" },
                { "Close", "Close" },
                { "Back", "Back" },
                
                // Messages
                { "LoadingData", "Loading data..." },
                { "PleaseWait", "Please wait..." },
                { "FieldRequired", "This field is required" },
                { "InvalidInput", "Invalid input" },
                { "Success", "Success" },
                { "Warning", "Warning" },
                { "Info", "Info" },
            }
        },
        {
            "uk", new Dictionary<string, string>
            {
                // Заголовки сторінок
                { "NewMigration", "Нова міграція" },
                { "CreateNewMigration", "Створити нову міграцію" },
                { "MigrationHistory", "Історія міграцій" },
                { "Home", "Головна" },
                
                // Мітки кроків
                { "Step1_Database", "Налаштування бази даних" },
                { "Step2_GoogleSheets", "Google Sheets" },
                { "Step3_Columns", "Зіставлення колонок" },
                { "Step4_Review", "Перегляд та міграція" },
                
                // Налаштування бази даних
                { "DatabaseType", "Тип бази даних" },
                { "SelectDatabaseType", "Виберіть тип бази даних" },
                { "PostgreSQL", "PostgreSQL" },
                { "SqlServer", "SQL Server" },
                { "ConnectionString", "Рядок підключення" },
                { "EnterConnectionString", "Введіть рядок підключення до вашої бази даних" },
                { "TestConnection", "Тестувати з'єднання" },
                { "ConnectionSuccessful", "З'єднання успішне!" },
                { "ConnectionFailed", "Помилка з'єднання. Будь ласка, перевірте рядок підключення." },
                { "TargetTable", "Цільова таблиця" },
                { "SelectTable", "Виберіть таблицю" },
                { "CreateNewTable", "Створити нову таблицю" },
                { "CreateNewTableName", "Назва нової таблиці" },
                
                // Google Sheets
                { "GoogleSheets", "Google Sheets" },
                { "SpreadsheetId", "ID Таблиці" },
                { "EnterSpreadsheetId", "Введіть ID таблиці з вашої URL-адреси Google Sheets" },
                { "SheetName", "Назва листа" },
                { "SelectSheet", "Виберіть лист зі таблиці" },
                { "LoadSheets", "Завантажити листи" },
                { "Loading", "Завантаження..." },
                { "Preview", "Попередній перегляд" },
                { "NoPreviewData", "Немає даних для попереднього перегляду" },
                
                // Зіставлення колонок
                { "SelectColumns", "Виберіть колонки" },
                { "ColumnName", "Назва колонки" },
                { "DataType", "Тип даних" },
                { "TargetColumnName", "Назва цільової колонки" },
                { "MapToExisting", "Зіставити з існуючою колонкою" },
                { "SampleValue", "Приклад значення" },
                { "SelectAll", "Вибрати все" },
                { "DeselectAll", "Зняти вибір зі всіх" },
                
                // Типи даних
                { "DataType_Text", "Текст" },
                { "DataType_Integer", "Ціле число" },
                { "DataType_BigInteger", "Велике ціле число" },
                { "DataType_Decimal", "Десяткове число" },
                { "DataType_Boolean", "Логічне" },
                { "DataType_DateTime", "Дата і час" },
                { "DataType_Date", "Дата" },
                { "DataType_Time", "Час" },
                { "DataType_Json", "JSON" },
                
                // Перегляд та міграція
                { "ReviewSettings", "Перегляд параметрів" },
                { "StartMigration", "Почати міграцію" },
                { "Cancel", "Скасувати" },
                { "Migrating", "Міграція..." },
                { "Complete", "Готово" },
                { "MigrationCompleted", "Міграція успішно завершена" },
                { "MigrationFailed", "Помилка міграції" },
                { "RecordsMigrated", "Записів перенесено" },
                { "TotalRecords", "Всього записів" },
                { "FetchTime", "Час завантаження" },
                { "InsertTime", "Час вставки" },
                { "TotalTime", "Загальний час" },
                { "Duration", "Тривалість" },
                { "Error", "Помилка" },
                { "Details", "Детальна інформація" },
                
                // Історія міграцій
                { "Status", "Статус" },
                { "CreatedAt", "Створено" },
                { "CompletedAt", "Завершено" },
                { "StartedAt", "Розпочато" },
                { "Actions", "Дії" },
                { "View", "Переглянути" },
                { "Delete", "Видалити" },
                { "Rollback", "Повернути" },
                { "DeleteConfirm", "Ви впевнені, що хочете видалити цю міграцію?" },
                { "RollbackConfirm", "Ви впевнені, що хочете повернути цю міграцію?" },
                
                // Значки статусу
                { "Status_Pending", "Очікування" },
                { "Status_InProgress", "У процесі" },
                { "Status_Completed", "Завершено" },
                { "Status_Failed", "Помилка" },
                
                // Основні дії
                { "Next", "Далі" },
                { "Previous", "Назад" },
                { "Finish", "Завершити" },
                { "Continue", "Продовжити" },
                { "Save", "Зберегти" },
                { "Submit", "Надіслати" },
                { "Close", "Закрити" },
                { "Back", "Назад" },
                
                // Повідомлення
                { "LoadingData", "Завантаження даних..." },
                { "PleaseWait", "Будь ласка, зачекайте..." },
                { "FieldRequired", "Це поле є обов'язковим" },
                { "InvalidInput", "Некоректне введення" },
                { "Success", "Успіх" },
                { "Warning", "Попередження" },
                { "Info", "Інформація" },
            }
        }
    };

    public void SetLanguage(string languageCode)
    {
        if (_translations.ContainsKey(languageCode))
        {
            _currentLanguage = languageCode;
        }
    }

    public string Translate(string key)
    {
        if (_translations[_currentLanguage].TryGetValue(key, out var translation))
        {
            return translation;
        }
        
        // Fallback to English if key not found
        if (_translations["en"].TryGetValue(key, out var englishTranslation))
        {
            return englishTranslation;
        }

        return key;
    }

    public string GetLanguage()
    {
        return _currentLanguage;
    }

    public List<string> GetAvailableLanguages()
    {
        return new List<string> { "en", "uk" };
    }

    public List<string> GetLanguageNames()
    {
        return new List<string> { "English", "Українська" };
    }
}
