using System;
using System.Data.SQLite;
using System.IO;

namespace TaskPlanner.Data
{
    /// <summary>
    /// Инициализация БД SQLite, строка подключения, создание таблиц.
    /// </summary>
    public static class Database
    {
        private static string _dbPath;
        private static string _connectionString;

        public static string ConnectionString
        {
            get { return _connectionString; }
        }

        public static void Initialize(string dbPath)
        {
            if (string.IsNullOrEmpty(dbPath))
                throw new ArgumentException("dbPath");

            _dbPath = dbPath;
            _connectionString = "Data Source=" + _dbPath + ";Version=3;Foreign Keys=True;";

            var dir = Path.GetDirectoryName(_dbPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            bool newDb = !File.Exists(_dbPath);

            if (newDb)
            {
                SQLiteConnection.CreateFile(_dbPath);
                CreateSchema();
            }
            else
            {
                EnsureSchema();
            }
        }

        private static void CreateSchema()
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
CREATE TABLE Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Login TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Role INTEGER NOT NULL,
    IsActive INTEGER NOT NULL DEFAULT 1,
    ManagerId INTEGER NULL,
    CreatedAt TEXT NOT NULL,
    UpdatedAt TEXT NULL
);

CREATE TABLE Tasks (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Title TEXT NOT NULL,
    Description TEXT NOT NULL,
    CreatorId INTEGER NOT NULL,
    ResponsibleManagerId INTEGER NOT NULL,
    ExecutorId INTEGER NOT NULL,
    CreatedDateTime TEXT NOT NULL,
    OriginalDeadline TEXT NOT NULL,
    CurrentDeadline TEXT NOT NULL,
    Priority INTEGER NOT NULL,
    Status INTEGER NOT NULL,
    CompletionDateTime TEXT NULL,
    CancellationReason TEXT NULL,
    OriginalTaskId INTEGER NULL
);

CREATE TABLE Problems (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TaskId INTEGER NOT NULL,
    ReporterId INTEGER NOT NULL,
    Text TEXT NOT NULL,
    ReportedAt TEXT NOT NULL,
    State INTEGER NOT NULL,
    ResolvedAt TEXT NULL,
    ResolverId INTEGER NULL
);

CREATE TABLE Comments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TaskId INTEGER NOT NULL,
    AuthorId INTEGER NOT NULL,
    Text TEXT NOT NULL,
    CreatedDateTime TEXT NOT NULL
);

CREATE TABLE History (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TaskId INTEGER NOT NULL,
    ActorId INTEGER NOT NULL,
    ActionType TEXT NOT NULL,
    ChangedAt TEXT NOT NULL,
    OldValue TEXT NULL,
    NewValue TEXT NULL,
    Description TEXT NULL
);

CREATE TABLE Notifications (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    RecipientId INTEGER NOT NULL,
    RelatedTaskId INTEGER NULL,
    EventType TEXT NOT NULL,
    Text TEXT NOT NULL,
    CreatedDateTime TEXT NOT NULL,
    State INTEGER NOT NULL
);

CREATE TABLE ManagerAssignments (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    EmployeeId INTEGER NOT NULL,
    PreviousManagerId INTEGER NULL,
    NewManagerId INTEGER NOT NULL,
    ChangedAt TEXT NOT NULL,
    ChangedById INTEGER NOT NULL
);

CREATE TABLE DeadlineHistory (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TaskId INTEGER NOT NULL,
    PreviousDeadline TEXT NOT NULL,
    NewDeadline TEXT NOT NULL,
    ChangedById INTEGER NOT NULL,
    ChangedAt TEXT NOT NULL
);
";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void EnsureSchema()
        {
            // Простая проверка наличия таблиц; при необходимости — пересоздание.
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Users'";
                    var result = cmd.ExecuteScalar();
                    if (result == null)
                    {
                        CreateSchema();
                    }
                }
            }
        }
    }
}