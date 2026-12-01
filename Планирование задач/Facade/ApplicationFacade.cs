using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using TaskPlanner.Data;
using TaskPlanner.Domain;
using TaskPlanner.Services;

namespace TaskPlanner.Facade
{
    /// <summary>
    /// Паттерн Facade: единая точка доступа к сервисам для UI.
    /// Инкапсулирует UnitOfWork, репозитории и бизнес-сервисы.
    /// </summary>
    public class ApplicationFacade
    {
        private readonly string _connectionString;

        public AuthService Auth { get; private set; }
        public TaskService Tasks { get; private set; }
        public ProblemService Problems { get; private set; }
        public CommentService Comments { get; private set; }
        public AdminService Admin { get; private set; }
        public NotificationService Notifications { get; private set; }

        public ApplicationFacade(string dbPath)
        {
            Database.Initialize(dbPath);
            _connectionString = Database.ConnectionString;

            var users = new UserRepository(_connectionString);
            var tasks = new TaskRepository(_connectionString);
            var problems = new ProblemRepository(_connectionString);
            var comments = new CommentRepository(_connectionString);
            var history = new HistoryRepository(_connectionString);
            var notif = new NotificationRepository(_connectionString);
            var assignments = new ManagerAssignmentRepository(_connectionString);
            var deadlines = new DeadlineHistoryRepository(_connectionString);

            Notifications = new NotificationService(notif);
            Auth = new AuthService(users);
            Tasks = new TaskService(tasks, history, deadlines, Notifications);
            Problems = new ProblemService(problems, tasks, history, Notifications);
            Comments = new CommentService(comments, tasks, Notifications);
            Admin = new AdminService(users, assignments, tasks);
        }

        public IUnitOfWork CreateUnitOfWork()
        {
            return new UnitOfWork(_connectionString);
        }

        public List<User> GetAllUsers() { return Admin.GetAll(); }
        public List<User> GetSubordinates(int managerId) { return Admin.GetSubordinates(managerId); }
        public User GetUser(int id) { return Admin.GetById(id); }

        public List<TaskItem> GetTasksForManager(int managerId) { return Tasks.GetTasksForManager(managerId); }
        public List<TaskItem> GetTasksForEmployee(int employeeId) { return Tasks.GetTasksForEmployee(employeeId); }
        public TaskItem GetTask(int id) { return Tasks.GetTask(id); }

        public List<Problem> GetProblems(int taskId) { return Problems.GetProblems(taskId); }
        public Problem GetActiveProblem(int taskId) { return Problems.GetActive(taskId); }
        public List<Comment> GetComments(int taskId) { return Comments.GetComments(taskId); }
        public List<Notification> GetNotifications(int userId) { return Notifications.GetForUser(userId); }
        public void MarkNotificationRead(int id) { Notifications.MarkRead(id); }

        public List<HistoryEntry> GetHistory(int taskId)
        {
            var repo = new HistoryRepository(_connectionString);
            return repo.GetByTask(taskId);
        }

        public List<DeadlineHistory> GetDeadlineHistory(int taskId)
        {
            var repo = new DeadlineHistoryRepository(_connectionString);
            return repo.GetByTask(taskId);
        }

        // ===== Начальное заполнение БД (тестовые пользователи) =====
        public void SeedDefaultUsers()
        {
            var all = Admin.GetAll();
            if (all.Count > 0) return;

            int adminId = Admin.CreateUser("Администратор Системы", "admin", "admin",
                UserRole.Administrator, null, true);
            int managerId = Admin.CreateUser("Иванов Иван Иванович", "manager", "manager",
                UserRole.Manager, null, true);
            int employeeId = Admin.CreateUser("Петров Пётр Петрович", "employee", "employee",
                UserRole.Employee, managerId, true);
            // Второй сотрудник
            Admin.CreateUser("Сидоров Сидор Сидорович", "employee2", "employee2",
                UserRole.Employee, managerId, true);
        }

        // ===== Смена состояния срока =====
        public bool IsDeadlineExpired(TaskItem task)
        {
            return task.IsActive && task.CurrentDeadline < DateTime.Now;
        }
    }
}