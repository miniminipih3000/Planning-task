using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using TaskPlanner.Domain;

namespace TaskPlanner.Data
{
    // ===== Вспомогательные методы =====
    internal static class DbConvert
    {
        public static object Nullable(object val)
        {
            return val ?? DBNull.Value;
        }

        public static DateTime ToDate(object val)
        {
            if (val == null || val == DBNull.Value) return DateTime.MinValue;
            return DateTime.Parse((string)val);
        }

        public static DateTime? ToDateNullable(object val)
        {
            if (val == null || val == DBNull.Value) return null;
            return DateTime.Parse((string)val);
        }

        public static string ToStr(object val)
        {
            if (val == null || val == DBNull.Value) return null;
            return (string)val;
        }

        public static int? ToIntNullable(object val)
        {
            if (val == null || val == DBNull.Value) return null;
            return Convert.ToInt32(val);
        }
    }

    // ===== Интерфейсы репозиториев =====
    public interface IUserRepository
    {
        User GetById(int id);
        User GetByLogin(string login);
        List<User> GetAll();
        List<User> GetSubordinates(int managerId);
        int Add(User user);
        void Update(User user);
    }

    public interface ITaskRepository
    {
        TaskItem GetById(int id);
        List<TaskItem> GetAll();
        List<TaskItem> GetByExecutor(int executorId);
        List<TaskItem> GetByManager(int managerId);
        List<TaskItem> GetActiveProblemsCheck(int taskId);
        int Add(TaskItem task);
        void Update(TaskItem task);
    }

    public interface IProblemRepository
    {
        Problem GetById(int id);
        List<Problem> GetByTask(int taskId);
        Problem GetActiveByTask(int taskId);
        int Add(Problem problem);
        void Update(Problem problem);
    }

    public interface ICommentRepository
    {
        List<Comment> GetByTask(int taskId);
        int Add(Comment comment);
    }

    public interface IHistoryRepository
    {
        List<HistoryEntry> GetByTask(int taskId);
        int Add(HistoryEntry entry);
    }

    public interface INotificationRepository
    {
        List<Notification> GetByRecipient(int recipientId);
        int Add(Notification notification);
        void MarkRead(int notificationId);
    }

    public interface IManagerAssignmentRepository
    {
        List<ManagerAssignment> GetByEmployee(int employeeId);
        int Add(ManagerAssignment assignment);
    }

    public interface IDeadlineHistoryRepository
    {
        List<DeadlineHistory> GetByTask(int taskId);
        int Add(DeadlineHistory history);
    }

    // ===== Реализации =====
    public class UserRepository : IUserRepository
    {
        private readonly string _cs;
        public UserRepository(string connectionString) { _cs = connectionString; }

        public User GetById(int id)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Users WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read()) return Map(r);
                    }
                }
            }
            return null;
        }

        public User GetByLogin(string login)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Users WHERE Login=@l";
                    cmd.Parameters.AddWithValue("@l", login);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read()) return Map(r);
                    }
                }
            }
            return null;
        }

        public List<User> GetAll()
        {
            var list = new List<User>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Users ORDER BY Id";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public List<User> GetSubordinates(int managerId)
        {
            var list = new List<User>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Users WHERE ManagerId=@m";
                    cmd.Parameters.AddWithValue("@m", managerId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public int Add(User user)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO Users
(FullName, Login, PasswordHash, Role, IsActive, ManagerId, CreatedAt, UpdatedAt)
VALUES (@fn, @lg, @ph, @rl, @ac, @mg, @cr, @up);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@fn", user.FullName);
                    cmd.Parameters.AddWithValue("@lg", user.Login);
                    cmd.Parameters.AddWithValue("@ph", user.PasswordHash);
                    cmd.Parameters.AddWithValue("@rl", (int)user.Role);
                    cmd.Parameters.AddWithValue("@ac", user.IsActive ? 1 : 0);
                    cmd.Parameters.AddWithValue("@mg", DbConvert.Nullable(user.ManagerId));
                    cmd.Parameters.AddWithValue("@cr", user.CreatedAt.ToString("o"));
                    cmd.Parameters.AddWithValue("@up", DbConvert.Nullable(user.UpdatedAt.HasValue ? (object)user.UpdatedAt.Value.ToString("o") : null));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void Update(User user)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"UPDATE Users SET
FullName=@fn, Login=@lg, PasswordHash=@ph, Role=@rl,
IsActive=@ac, ManagerId=@mg, UpdatedAt=@up WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@fn", user.FullName);
                    cmd.Parameters.AddWithValue("@lg", user.Login);
                    cmd.Parameters.AddWithValue("@ph", user.PasswordHash);
                    cmd.Parameters.AddWithValue("@rl", (int)user.Role);
                    cmd.Parameters.AddWithValue("@ac", user.IsActive ? 1 : 0);
                    cmd.Parameters.AddWithValue("@mg", DbConvert.Nullable(user.ManagerId));
                    cmd.Parameters.AddWithValue("@up", user.UpdatedAt.HasValue ? (object)user.UpdatedAt.Value.ToString("o") : null);
                    cmd.Parameters.AddWithValue("@id", user.Id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static User Map(SQLiteDataReader r)
        {
            return new User
            {
                Id = Convert.ToInt32(r["Id"]),
                FullName = (string)r["FullName"],
                Login = (string)r["Login"],
                PasswordHash = (string)r["PasswordHash"],
                Role = (UserRole)Convert.ToInt32(r["Role"]),
                IsActive = Convert.ToInt32(r["IsActive"]) == 1,
                ManagerId = DbConvert.ToIntNullable(r["ManagerId"]),
                CreatedAt = DbConvert.ToDate(r["CreatedAt"]),
                UpdatedAt = DbConvert.ToDateNullable(r["UpdatedAt"])
            };
        }
    }

    public class TaskRepository : ITaskRepository
    {
        private readonly string _cs;
        public TaskRepository(string connectionString) { _cs = connectionString; }

        public TaskItem GetById(int id)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Tasks WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read()) return Map(r);
                    }
                }
            }
            return null;
        }

        public List<TaskItem> GetAll()
        {
            var list = new List<TaskItem>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Tasks ORDER BY Id DESC";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public List<TaskItem> GetByExecutor(int executorId)
        {
            var list = new List<TaskItem>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Tasks WHERE ExecutorId=@e ORDER BY Id DESC";
                    cmd.Parameters.AddWithValue("@e", executorId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public List<TaskItem> GetByManager(int managerId)
        {
            var list = new List<TaskItem>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Tasks WHERE ResponsibleManagerId=@m ORDER BY Id DESC";
                    cmd.Parameters.AddWithValue("@m", managerId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public List<TaskItem> GetActiveProblemsCheck(int taskId)
        {
            // Заглушка-обёртка для совместимости
            return new List<TaskItem>();
        }

        public int Add(TaskItem task)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO Tasks
(Title, Description, CreatorId, ResponsibleManagerId, ExecutorId,
 CreatedDateTime, OriginalDeadline, CurrentDeadline, Priority, Status,
 CompletionDateTime, CancellationReason, OriginalTaskId)
VALUES (@tt, @ds, @cr, @rm, @ex, @cd, @od, @cld, @pr, @st, @cmp, @cnl, @ot);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@tt", task.Title);
                    cmd.Parameters.AddWithValue("@ds", task.Description);
                    cmd.Parameters.AddWithValue("@cr", task.CreatorId);
                    cmd.Parameters.AddWithValue("@rm", task.ResponsibleManagerId);
                    cmd.Parameters.AddWithValue("@ex", task.ExecutorId);
                    cmd.Parameters.AddWithValue("@cd", task.CreatedDateTime.ToString("o"));
                    cmd.Parameters.AddWithValue("@od", task.OriginalDeadline.ToString("o"));
                    cmd.Parameters.AddWithValue("@cld", task.CurrentDeadline.ToString("o"));
                    cmd.Parameters.AddWithValue("@pr", (int)task.Priority);
                    cmd.Parameters.AddWithValue("@st", (int)task.Status);
                    cmd.Parameters.AddWithValue("@cmp", DbConvert.Nullable(task.CompletionDateTime.HasValue ? (object)task.CompletionDateTime.Value.ToString("o") : null));
                    cmd.Parameters.AddWithValue("@cnl", DbConvert.Nullable(task.CancellationReason));
                    cmd.Parameters.AddWithValue("@ot", DbConvert.Nullable(task.OriginalTaskId));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void Update(TaskItem task)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"UPDATE Tasks SET
Title=@tt, Description=@ds, ResponsibleManagerId=@rm, ExecutorId=@ex,
CurrentDeadline=@cld, Priority=@pr, Status=@st,
CompletionDateTime=@cmp, CancellationReason=@cnl, OriginalTaskId=@ot
WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@tt", task.Title);
                    cmd.Parameters.AddWithValue("@ds", task.Description);
                    cmd.Parameters.AddWithValue("@rm", task.ResponsibleManagerId);
                    cmd.Parameters.AddWithValue("@ex", task.ExecutorId);
                    cmd.Parameters.AddWithValue("@cld", task.CurrentDeadline.ToString("o"));
                    cmd.Parameters.AddWithValue("@pr", (int)task.Priority);
                    cmd.Parameters.AddWithValue("@st", (int)task.Status);
                    cmd.Parameters.AddWithValue("@cmp", DbConvert.Nullable(task.CompletionDateTime.HasValue ? (object)task.CompletionDateTime.Value.ToString("o") : null));
                    cmd.Parameters.AddWithValue("@cnl", DbConvert.Nullable(task.CancellationReason));
                    cmd.Parameters.AddWithValue("@ot", DbConvert.Nullable(task.OriginalTaskId));
                    cmd.Parameters.AddWithValue("@id", task.Id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static TaskItem Map(SQLiteDataReader r)
        {
            return new TaskItem
            {
                Id = Convert.ToInt32(r["Id"]),
                Title = (string)r["Title"],
                Description = (string)r["Description"],
                CreatorId = Convert.ToInt32(r["CreatorId"]),
                ResponsibleManagerId = Convert.ToInt32(r["ResponsibleManagerId"]),
                ExecutorId = Convert.ToInt32(r["ExecutorId"]),
                CreatedDateTime = DbConvert.ToDate(r["CreatedDateTime"]),
                OriginalDeadline = DbConvert.ToDate(r["OriginalDeadline"]),
                CurrentDeadline = DbConvert.ToDate(r["CurrentDeadline"]),
                Priority = (TaskPriority)Convert.ToInt32(r["Priority"]),
                Status = (TaskStatus)Convert.ToInt32(r["Status"]),
                CompletionDateTime = DbConvert.ToDateNullable(r["CompletionDateTime"]),
                CancellationReason = DbConvert.ToStr(r["CancellationReason"]),
                OriginalTaskId = DbConvert.ToIntNullable(r["OriginalTaskId"])
            };
        }
    }

    public class ProblemRepository : IProblemRepository
    {
        private readonly string _cs;
        public ProblemRepository(string connectionString) { _cs = connectionString; }

        public Problem GetById(int id)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Problems WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read()) return Map(r);
                    }
                }
            }
            return null;
        }

        public List<Problem> GetByTask(int taskId)
        {
            var list = new List<Problem>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Problems WHERE TaskId=@t ORDER BY Id";
                    cmd.Parameters.AddWithValue("@t", taskId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) list.Add(Map(r));
                    }
                }
            }
            return list;
        }

        public Problem GetActiveByTask(int taskId)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Problems WHERE TaskId=@t AND State=@s ORDER BY Id DESC LIMIT 1";
                    cmd.Parameters.AddWithValue("@t", taskId);
                    cmd.Parameters.AddWithValue("@s", (int)ProblemState.RequiresAttention);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read()) return Map(r);
                    }
                }
            }
            return null;
        }

        public int Add(Problem problem)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO Problems
(TaskId, ReporterId, Text, ReportedAt, State, ResolvedAt, ResolverId)
VALUES (@t, @rp, @tx, @ra, @st, @rs, @rv);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@t", problem.TaskId);
                    cmd.Parameters.AddWithValue("@rp", problem.ReporterId);
                    cmd.Parameters.AddWithValue("@tx", problem.Text);
                    cmd.Parameters.AddWithValue("@ra", problem.ReportedAt.ToString("o"));
                    cmd.Parameters.AddWithValue("@st", (int)problem.State);
                    cmd.Parameters.AddWithValue("@rs", DbConvert.Nullable(problem.ResolvedAt.HasValue ? (object)problem.ResolvedAt.Value.ToString("o") : null));
                    cmd.Parameters.AddWithValue("@rv", DbConvert.Nullable(problem.ResolverId));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void Update(Problem problem)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"UPDATE Problems SET
State=@st, ResolvedAt=@rs, ResolverId=@rv WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@st", (int)problem.State);
                    cmd.Parameters.AddWithValue("@rs", DbConvert.Nullable(problem.ResolvedAt.HasValue ? (object)problem.ResolvedAt.Value.ToString("o") : null));
                    cmd.Parameters.AddWithValue("@rv", DbConvert.Nullable(problem.ResolverId));
                    cmd.Parameters.AddWithValue("@id", problem.Id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static Problem Map(SQLiteDataReader r)
        {
            return new Problem
            {
                Id = Convert.ToInt32(r["Id"]),
                TaskId = Convert.ToInt32(r["TaskId"]),
                ReporterId = Convert.ToInt32(r["ReporterId"]),
                Text = (string)r["Text"],
                ReportedAt = DbConvert.ToDate(r["ReportedAt"]),
                State = (ProblemState)Convert.ToInt32(r["State"]),
                ResolvedAt = DbConvert.ToDateNullable(r["ResolvedAt"]),
                ResolverId = DbConvert.ToIntNullable(r["ResolverId"])
            };
        }
    }

    public class CommentRepository : ICommentRepository
    {
        private readonly string _cs;
        public CommentRepository(string connectionString) { _cs = connectionString; }

        public List<Comment> GetByTask(int taskId)
        {
            var list = new List<Comment>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Comments WHERE TaskId=@t ORDER BY Id";
                    cmd.Parameters.AddWithValue("@t", taskId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new Comment
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                TaskId = Convert.ToInt32(r["TaskId"]),
                                AuthorId = Convert.ToInt32(r["AuthorId"]),
                                Text = (string)r["Text"],
                                CreatedDateTime = DbConvert.ToDate(r["CreatedDateTime"])
                            });
                        }
                    }
                }
            }
            return list;
        }

        public int Add(Comment comment)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO Comments
(TaskId, AuthorId, Text, CreatedDateTime)
VALUES (@t, @a, @tx, @cd);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@t", comment.TaskId);
                    cmd.Parameters.AddWithValue("@a", comment.AuthorId);
                    cmd.Parameters.AddWithValue("@tx", comment.Text);
                    cmd.Parameters.AddWithValue("@cd", comment.CreatedDateTime.ToString("o"));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }
    }

    public class HistoryRepository : IHistoryRepository
    {
        private readonly string _cs;
        public HistoryRepository(string connectionString) { _cs = connectionString; }

        public List<HistoryEntry> GetByTask(int taskId)
        {
            var list = new List<HistoryEntry>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM History WHERE TaskId=@t ORDER BY Id";
                    cmd.Parameters.AddWithValue("@t", taskId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new HistoryEntry
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                TaskId = Convert.ToInt32(r["TaskId"]),
                                ActorId = Convert.ToInt32(r["ActorId"]),
                                ActionType = (string)r["ActionType"],
                                ChangedAt = DbConvert.ToDate(r["ChangedAt"]),
                                OldValue = DbConvert.ToStr(r["OldValue"]),
                                NewValue = DbConvert.ToStr(r["NewValue"]),
                                Description = DbConvert.ToStr(r["Description"])
                            });
                        }
                    }
                }
            }
            return list;
        }

        public int Add(HistoryEntry entry)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO History
(TaskId, ActorId, ActionType, ChangedAt, OldValue, NewValue, Description)
VALUES (@t, @a, @at, @cd, @ov, @nv, @ds);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@t", entry.TaskId);
                    cmd.Parameters.AddWithValue("@a", entry.ActorId);
                    cmd.Parameters.AddWithValue("@at", entry.ActionType);
                    cmd.Parameters.AddWithValue("@cd", entry.ChangedAt.ToString("o"));
                    cmd.Parameters.AddWithValue("@ov", DbConvert.Nullable(entry.OldValue));
                    cmd.Parameters.AddWithValue("@nv", DbConvert.Nullable(entry.NewValue));
                    cmd.Parameters.AddWithValue("@ds", DbConvert.Nullable(entry.Description));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }
    }

    public class NotificationRepository : INotificationRepository
    {
        private readonly string _cs;
        public NotificationRepository(string connectionString) { _cs = connectionString; }

        public List<Notification> GetByRecipient(int recipientId)
        {
            var list = new List<Notification>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM Notifications WHERE RecipientId=@r ORDER BY Id DESC";
                    cmd.Parameters.AddWithValue("@r", recipientId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) list.Add(Map(reader));
                    }
                }
            }
            return list;
        }

        public int Add(Notification notification)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO Notifications
(RecipientId, RelatedTaskId, EventType, Text, CreatedDateTime, State)
VALUES (@r, @t, @et, @tx, @cd, @st);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@r", notification.RecipientId);
                    cmd.Parameters.AddWithValue("@t", DbConvert.Nullable(notification.RelatedTaskId));
                    cmd.Parameters.AddWithValue("@et", notification.EventType);
                    cmd.Parameters.AddWithValue("@tx", notification.Text);
                    cmd.Parameters.AddWithValue("@cd", notification.CreatedDateTime.ToString("o"));
                    cmd.Parameters.AddWithValue("@st", (int)notification.State);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void MarkRead(int notificationId)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Notifications SET State=@s WHERE Id=@id";
                    cmd.Parameters.AddWithValue("@s", (int)NotificationState.Read);
                    cmd.Parameters.AddWithValue("@id", notificationId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static Notification Map(SQLiteDataReader r)
        {
            return new Notification
            {
                Id = Convert.ToInt32(r["Id"]),
                RecipientId = Convert.ToInt32(r["RecipientId"]),
                RelatedTaskId = DbConvert.ToIntNullable(r["RelatedTaskId"]),
                EventType = (string)r["EventType"],
                Text = (string)r["Text"],
                CreatedDateTime = DbConvert.ToDate(r["CreatedDateTime"]),
                State = (NotificationState)Convert.ToInt32(r["State"])
            };
        }
    }

    public class ManagerAssignmentRepository : IManagerAssignmentRepository
    {
        private readonly string _cs;
        public ManagerAssignmentRepository(string connectionString) { _cs = connectionString; }

        public List<ManagerAssignment> GetByEmployee(int employeeId)
        {
            var list = new List<ManagerAssignment>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM ManagerAssignments WHERE EmployeeId=@e ORDER BY Id";
                    cmd.Parameters.AddWithValue("@e", employeeId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new ManagerAssignment
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                EmployeeId = Convert.ToInt32(r["EmployeeId"]),
                                PreviousManagerId = DbConvert.ToIntNullable(r["PreviousManagerId"]),
                                NewManagerId = Convert.ToInt32(r["NewManagerId"]),
                                ChangedAt = DbConvert.ToDate(r["ChangedAt"]),
                                ChangedById = Convert.ToInt32(r["ChangedById"])
                            });
                        }
                    }
                }
            }
            return list;
        }

        public int Add(ManagerAssignment assignment)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO ManagerAssignments
(EmployeeId, PreviousManagerId, NewManagerId, ChangedAt, ChangedById)
VALUES (@e, @p, @n, @c, @b);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@e", assignment.EmployeeId);
                    cmd.Parameters.AddWithValue("@p", DbConvert.Nullable(assignment.PreviousManagerId));
                    cmd.Parameters.AddWithValue("@n", assignment.NewManagerId);
                    cmd.Parameters.AddWithValue("@c", assignment.ChangedAt.ToString("o"));
                    cmd.Parameters.AddWithValue("@b", assignment.ChangedById);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }
    }

    public class DeadlineHistoryRepository : IDeadlineHistoryRepository
    {
        private readonly string _cs;
        public DeadlineHistoryRepository(string connectionString) { _cs = connectionString; }

        public List<DeadlineHistory> GetByTask(int taskId)
        {
            var list = new List<DeadlineHistory>();
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM DeadlineHistory WHERE TaskId=@t ORDER BY Id";
                    cmd.Parameters.AddWithValue("@t", taskId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new DeadlineHistory
                            {
                                Id = Convert.ToInt32(r["Id"]),
                                TaskId = Convert.ToInt32(r["TaskId"]),
                                PreviousDeadline = DbConvert.ToDate(r["PreviousDeadline"]),
                                NewDeadline = DbConvert.ToDate(r["NewDeadline"]),
                                ChangedById = Convert.ToInt32(r["ChangedById"]),
                                ChangedAt = DbConvert.ToDate(r["ChangedAt"])
                            });
                        }
                    }
                }
            }
            return list;
        }

        public int Add(DeadlineHistory history)
        {
            using (var conn = new SQLiteConnection(_cs))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO DeadlineHistory
(TaskId, PreviousDeadline, NewDeadline, ChangedById, ChangedAt)
VALUES (@t, @p, @n, @c, @d);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@t", history.TaskId);
                    cmd.Parameters.AddWithValue("@p", history.PreviousDeadline.ToString("o"));
                    cmd.Parameters.AddWithValue("@n", history.NewDeadline.ToString("o"));
                    cmd.Parameters.AddWithValue("@c", history.ChangedById);
                    cmd.Parameters.AddWithValue("@d", history.ChangedAt.ToString("o"));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }
    }

    // ===== Unit of Work =====
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        ITaskRepository Tasks { get; }
        IProblemRepository Problems { get; }
        ICommentRepository Comments { get; }
        IHistoryRepository History { get; }
        INotificationRepository Notifications { get; }
        IManagerAssignmentRepository ManagerAssignments { get; }
        IDeadlineHistoryRepository DeadlineHistory { get; }
        void Commit();
        void Rollback();
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly string _cs;
        private SQLiteConnection _connection;
        private SQLiteTransaction _transaction;

        public UnitOfWork(string connectionString)
        {
            _cs = connectionString;
            _connection = new SQLiteConnection(_cs);
            _connection.Open();
            _transaction = _connection.BeginTransaction();

            Users = new UserRepository(_cs);
            Tasks = new TaskRepository(_cs);
            Problems = new ProblemRepository(_cs);
            Comments = new CommentRepository(_cs);
            History = new HistoryRepository(_cs);
            Notifications = new NotificationRepository(_cs);
            ManagerAssignments = new ManagerAssignmentRepository(_cs);
            DeadlineHistory = new DeadlineHistoryRepository(_cs);
        }

        public IUserRepository Users { get; private set; }
        public ITaskRepository Tasks { get; private set; }
        public IProblemRepository Problems { get; private set; }
        public ICommentRepository Comments { get; private set; }
        public IHistoryRepository History { get; private set; }
        public INotificationRepository Notifications { get; private set; }
        public IManagerAssignmentRepository ManagerAssignments { get; private set; }
        public IDeadlineHistoryRepository DeadlineHistory { get; private set; }

        public void Commit()
        {
            try
            {
                _transaction.Commit();
            }
            finally
            {
                _transaction.Dispose();
                _transaction = _connection.BeginTransaction();
            }
        }

        public void Rollback()
        {
            try
            {
                _transaction.Rollback();
            }
            finally
            {
                _transaction.Dispose();
                _transaction = _connection.BeginTransaction();
            }
        }

        public void Dispose()
        {
            if (_transaction != null) { _transaction.Dispose(); _transaction = null; }
            if (_connection != null) { _connection.Dispose(); _connection = null; }
        }
    }
}