using System;
using System.Collections.Generic;
using System.Linq;
using TaskPlanner.Data;
using TaskPlanner.Domain;
using TaskPlanner.Domain.States;

namespace TaskPlanner.Services
{
    // ===== Observer =====
    public class NotificationEventArgs : EventArgs
    {
        public Notification Notification { get; set; }
        public NotificationEventArgs(Notification n) { Notification = n; }
    }

    public class NotificationService
    {
        private readonly INotificationRepository _repo;
        public event EventHandler<NotificationEventArgs> NotificationCreated;

        public NotificationService(INotificationRepository repo)
        {
            _repo = repo;
        }

        public void Create(int recipientId, int? taskId, string eventType, string text)
        {
            var n = new Notification
            {
                RecipientId = recipientId,
                RelatedTaskId = taskId,
                EventType = eventType,
                Text = text,
                CreatedDateTime = DateTime.Now,
                State = NotificationState.New
            };
            _repo.Add(n);
            OnNotificationCreated(n);
        }

        protected virtual void OnNotificationCreated(Notification n)
        {
            var handler = NotificationCreated;
            if (handler != null) handler(this, new NotificationEventArgs(n));
        }

        public List<Notification> GetForUser(int userId)
        {
            return _repo.GetByRecipient(userId);
        }

        public void MarkRead(int notificationId)
        {
            _repo.MarkRead(notificationId);
        }
    }

    // ===== Сервис авторизации =====
    public class AuthService
    {
        private readonly IUserRepository _users;
        public AuthService(IUserRepository users) { _users = users; }

        public User Authenticate(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Пустые поля не допускаются");

            var user = _users.GetByLogin(login);
            if (user == null) throw new InvalidOperationException("Неверный логин или пароль");

            // Простое сравнение (учебный проект)
            if (user.PasswordHash != password)
                throw new InvalidOperationException("Неверный логин или пароль");

            if (!user.IsActive)
                throw new InvalidOperationException("Учётная запись деактивирована");

            return user;
        }
    }

    // ===== Сервис задач =====
    public class TaskService
    {
        private readonly ITaskRepository _tasks;
        private readonly IHistoryRepository _history;
        private readonly IDeadlineHistoryRepository _deadlineHistory;
        private readonly NotificationService _notifications;

        public TaskService(ITaskRepository tasks, IHistoryRepository history,
            IDeadlineHistoryRepository deadlineHistory, NotificationService notifications)
        {
            _tasks = tasks;
            _history = history;
            _deadlineHistory = deadlineHistory;
            _notifications = notifications;
        }

        public int CreateTask(User current, int executorId, string title, string description,
            DateTime deadline, TaskPriority priority, IUserRepository users)
        {
            // Только руководитель
            if (current.Role != UserRole.Manager)
                throw new InvalidOperationException("Только руководитель может создавать задачи");

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
                throw new InvalidOperationException("Заполните обязательные поля");

            if (deadline <= DateTime.Now)
                throw new InvalidOperationException("Срок должен быть позже текущего времени");

            var executor = users.GetById(executorId);
            if (executor == null || !executor.IsActive)
                throw new InvalidOperationException("Исполнитель неактивен или не существует");

            // Проверка зоны ответственности
            if (executorId != current.Id && executor.ManagerId != current.Id)
                throw new InvalidOperationException("Исполнитель вне зоны ответственности");

            var task = new TaskItem
            {
                Title = title,
                Description = description,
                CreatorId = current.Id,
                ResponsibleManagerId = current.Id,
                ExecutorId = executorId,
                CreatedDateTime = DateTime.Now,
                OriginalDeadline = deadline,
                CurrentDeadline = deadline,
                Priority = priority,
                Status = TaskStatus.New
            };

            int id = _tasks.Add(task);
            task.Id = id;

            _history.Add(new HistoryEntry
            {
                TaskId = id,
                ActorId = current.Id,
                ActionType = "Создание",
                ChangedAt = DateTime.Now,
                OldValue = null,
                NewValue = task.Title,
                Description = "Задача создана"
            });

            _notifications.Create(executorId, id, "TaskCreated",
                "Вам назначена задача №" + id + ": " + title);

            return id;
        }

        public void StartTask(User current, int taskId)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (task.ExecutorId != current.Id)
                throw new InvalidOperationException("Только исполнитель может начать выполнение");
            if (task.Status != TaskStatus.New)
                throw new InvalidOperationException("Задачу нельзя перевести в работу из текущего статуса");

            var old = task.Status;
            task.Status = TaskStatus.InProgress;
            _tasks.Update(task);

            _history.Add(new HistoryEntry
            {
                TaskId = taskId,
                ActorId = current.Id,
                ActionType = "Изменение статуса",
                OldValue = old.ToString(),
                NewValue = task.Status.ToString(),
                Description = "Начало выполнения"
            });

            _notifications.Create(task.ResponsibleManagerId, taskId, "TaskStarted",
                "Задача №" + taskId + " переведена в работу");
        }

        public void CompleteTask(User current, int taskId, IProblemRepository problems)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (task.ExecutorId != current.Id)
                throw new InvalidOperationException("Только исполнитель может завершить задачу");
            if (task.Status != TaskStatus.InProgress)
                throw new InvalidOperationException("Задача не в работе");

            var active = problems.GetActiveByTask(taskId);
            if (active != null)
                throw new InvalidOperationException("Нельзя завершить: есть активная проблема");

            var old = task.Status;
            task.Status = TaskStatus.Completed;
            task.CompletionDateTime = DateTime.Now;
            _tasks.Update(task);

            _history.Add(new HistoryEntry
            {
                TaskId = taskId,
                ActorId = current.Id,
                ActionType = "Изменение статуса",
                OldValue = old.ToString(),
                NewValue = task.Status.ToString(),
                Description = "Задача выполнена"
            });

            _notifications.Create(task.ResponsibleManagerId, taskId, "TaskCompleted",
                "Задача №" + taskId + " выполнена");
        }

        public void CancelTask(User current, int taskId, string reason)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (current.Role != UserRole.Manager || task.ResponsibleManagerId != current.Id)
                throw new InvalidOperationException("Только ответственный руководитель может отменить задачу");
            if (!task.IsActive)
                throw new InvalidOperationException("Закрытую задачу нельзя отменить");
            if (string.IsNullOrWhiteSpace(reason))
                throw new InvalidOperationException("Укажите причину отмены");

            var old = task.Status;
            task.Status = TaskStatus.Cancelled;
            task.CancellationReason = reason;
            _tasks.Update(task);

            _history.Add(new HistoryEntry
            {
                TaskId = taskId,
                ActorId = current.Id,
                ActionType = "Отмена",
                OldValue = old.ToString(),
                NewValue = task.Status.ToString(),
                Description = reason
            });

            _notifications.Create(task.ExecutorId, taskId, "TaskCancelled",
                "Задача №" + taskId + " отменена. Причина: " + reason);
        }

        public void ChangeDeadline(User current, int taskId, DateTime newDeadline)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (task.IsClosed)
                throw new InvalidOperationException("Закрытую задачу нельзя изменять");
            if (newDeadline <= DateTime.Now)
                throw new InvalidOperationException("Новый срок должен быть позже текущего времени");

            bool allowed = current.Role == UserRole.Manager && task.ResponsibleManagerId == current.Id;
            if (!allowed && current.Id != task.ExecutorId)
                throw new InvalidOperationException("Нет прав на изменение срока");

            var old = task.CurrentDeadline;
            task.CurrentDeadline = newDeadline;
            _tasks.Update(task);

            _deadlineHistory.Add(new DeadlineHistory
            {
                TaskId = taskId,
                PreviousDeadline = old,
                NewDeadline = newDeadline,
                ChangedById = current.Id,
                ChangedAt = DateTime.Now
            });

            _history.Add(new HistoryEntry
            {
                TaskId = taskId,
                ActorId = current.Id,
                ActionType = "Изменение срока",
                OldValue = old.ToString("g"),
                NewValue = newDeadline.ToString("g"),
                Description = "Перенос срока"
            });

            if (current.Role == UserRole.Employee)
            {
                _notifications.Create(task.ResponsibleManagerId, taskId, "DeadlineChanged",
                    "Сотрудник перенёс срок задачи №" + taskId);
            }
            else
            {
                _notifications.Create(task.ExecutorId, taskId, "DeadlineChanged",
                    "Руководитель изменил срок задачи №" + taskId);
            }
        }

        public void EditTask(User current, TaskItem updated, IUserRepository users)
        {
            var task = _tasks.GetById(updated.Id);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (current.Role != UserRole.Manager || task.ResponsibleManagerId != current.Id)
                throw new InvalidOperationException("Нет прав на редактирование");
            if (task.IsClosed)
                throw new InvalidOperationException("Закрытую задачу нельзя изменять");

            // Изменение исполнителя
            if (updated.ExecutorId != task.ExecutorId)
            {
                var ex = users.GetById(updated.ExecutorId);
                if (ex == null || !ex.IsActive)
                    throw new InvalidOperationException("Новый исполнитель неактивен");
                if (ex.Id != current.Id && ex.ManagerId != current.Id)
                    throw new InvalidOperationException("Исполнитель вне зоны ответственности");

                _history.Add(new HistoryEntry
                {
                    TaskId = task.Id,
                    ActorId = current.Id,
                    ActionType = "Изменение исполнителя",
                    OldValue = task.ExecutorId.ToString(),
                    NewValue = updated.ExecutorId.ToString(),
                    Description = "Смена исполнителя"
                });
            }

            if (updated.Title != task.Title)
            {
                _history.Add(new HistoryEntry
                {
                    TaskId = task.Id,
                    ActorId = current.Id,
                    ActionType = "Изменение названия",
                    OldValue = task.Title,
                    NewValue = updated.Title,
                    Description = null
                });
            }

            if (updated.Description != task.Description)
            {
                _history.Add(new HistoryEntry
                {
                    TaskId = task.Id,
                    ActorId = current.Id,
                    ActionType = "Изменение описания",
                    OldValue = task.Description,
                    NewValue = updated.Description,
                    Description = null
                });
            }

            if (updated.Priority != task.Priority)
            {
                _history.Add(new HistoryEntry
                {
                    TaskId = task.Id,
                    ActorId = current.Id,
                    ActionType = "Изменение приоритета",
                    OldValue = task.Priority.ToString(),
                    NewValue = updated.Priority.ToString(),
                    Description = null
                });
            }

            if (updated.CurrentDeadline != task.CurrentDeadline)
            {
                if (updated.CurrentDeadline <= DateTime.Now)
                    throw new InvalidOperationException("Новый срок должен быть позже текущего времени");

                _deadlineHistory.Add(new DeadlineHistory
                {
                    TaskId = task.Id,
                    PreviousDeadline = task.CurrentDeadline,
                    NewDeadline = updated.CurrentDeadline,
                    ChangedById = current.Id,
                    ChangedAt = DateTime.Now
                });
                _history.Add(new HistoryEntry
                {
                    TaskId = task.Id,
                    ActorId = current.Id,
                    ActionType = "Изменение срока",
                    OldValue = task.CurrentDeadline.ToString("g"),
                    NewValue = updated.CurrentDeadline.ToString("g"),
                    Description = null
                });
            }

            task.Title = updated.Title;
            task.Description = updated.Description;
            task.ExecutorId = updated.ExecutorId;
            task.Priority = updated.Priority;
            task.CurrentDeadline = updated.CurrentDeadline;
            _tasks.Update(task);

            _notifications.Create(task.ExecutorId, task.Id, "TaskEdited",
                "Задача №" + task.Id + " изменена руководителем");
        }

        public int CreateCorrectionTask(User current, int sourceTaskId, int executorId,
            string title, DateTime deadline, TaskPriority priority, IUserRepository users)
        {
            var src = _tasks.GetById(sourceTaskId);
            if (src == null) throw new InvalidOperationException("Исходная задача не найдена");
            if (src.Status != TaskStatus.Completed)
                throw new InvalidOperationException("Исходная задача должна быть выполнена");

            if (string.IsNullOrWhiteSpace(title))
                title = "Исправление результата по задаче №" + sourceTaskId;

            var task = new TaskItem
            {
                Title = title,
                Description = "Доработка результата задачи №" + sourceTaskId,
                CreatorId = current.Id,
                ResponsibleManagerId = current.Id,
                ExecutorId = executorId,
                CreatedDateTime = DateTime.Now,
                OriginalDeadline = deadline,
                CurrentDeadline = deadline,
                Priority = priority,
                Status = TaskStatus.New,
                OriginalTaskId = sourceTaskId
            };
            int id = _tasks.Add(task);
            task.Id = id;

            _history.Add(new HistoryEntry
            {
                TaskId = id,
                ActorId = current.Id,
                ActionType = "Создание задачи на исправление",
                OldValue = null,
                NewValue = "Ссылка на задачу №" + sourceTaskId,
                Description = null
            });

            _notifications.Create(executorId, id, "CorrectionTaskCreated",
                "Создана задача на исправление №" + id + " по задаче №" + sourceTaskId);

            return id;
        }

        public List<TaskItem> GetTasksForManager(int managerId)
        {
            return _tasks.GetByManager(managerId);
        }

        public List<TaskItem> GetTasksForEmployee(int employeeId)
        {
            return _tasks.GetByExecutor(employeeId);
        }

        public TaskItem GetTask(int id) { return _tasks.GetById(id); }
    }

    // ===== Сервис проблем =====
    public class ProblemService
    {
        private readonly IProblemRepository _problems;
        private readonly ITaskRepository _tasks;
        private readonly IHistoryRepository _history;
        private readonly NotificationService _notifications;

        public ProblemService(IProblemRepository problems, ITaskRepository tasks,
            IHistoryRepository history, NotificationService notifications)
        {
            _problems = problems;
            _tasks = tasks;
            _history = history;
            _notifications = notifications;
        }

        public void ReportProblem(User current, int taskId, string text)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (task.ExecutorId != current.Id)
                throw new InvalidOperationException("Только исполнитель может сообщить о проблеме");
            if (!task.IsActive)
                throw new InvalidOperationException("Задача неактивна");
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException("Опишите проблему");

            var active = _problems.GetActiveByTask(taskId);
            if (active != null)
                throw new InvalidOperationException("По задаче уже есть активная проблема");

            var p = new Problem
            {
                TaskId = taskId,
                ReporterId = current.Id,
                Text = text,
                ReportedAt = DateTime.Now,
                State = ProblemState.RequiresAttention
            };
            _problems.Add(p);

            _history.Add(new HistoryEntry
            {
                TaskId = taskId,
                ActorId = current.Id,
                ActionType = "Проблема",
                OldValue = null,
                NewValue = ProblemState.RequiresAttention.ToString(),
                Description = text
            });

            _notifications.Create(task.ResponsibleManagerId, taskId, "ProblemReported",
                "Сообщено о проблеме по задаче №" + taskId + ": " + text);
        }

        public void ResolveProblem(User current, int problemId)
        {
            var p = _problems.GetById(problemId);
            if (p == null) throw new InvalidOperationException("Проблема не найдена");
            var task = _tasks.GetById(p.TaskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (current.Role != UserRole.Manager || task.ResponsibleManagerId != current.Id)
                throw new InvalidOperationException("Только ответственный руководитель может решить проблему");
            if (p.State == ProblemState.Resolved)
                throw new InvalidOperationException("Проблема уже решена");

            p.State = ProblemState.Resolved;
            p.ResolvedAt = DateTime.Now;
            p.ResolverId = current.Id;
            _problems.Update(p);

            _history.Add(new HistoryEntry
            {
                TaskId = p.TaskId,
                ActorId = current.Id,
                ActionType = "Решение проблемы",
                OldValue = ProblemState.RequiresAttention.ToString(),
                NewValue = ProblemState.Resolved.ToString(),
                Description = null
            });

            _notifications.Create(task.ExecutorId, p.TaskId, "ProblemResolved",
                "Проблема по задаче №" + p.TaskId + " решена");
        }

        public List<Problem> GetProblems(int taskId) { return _problems.GetByTask(taskId); }
        public Problem GetActive(int taskId) { return _problems.GetActiveByTask(taskId); }
    }

    // ===== Сервис комментариев =====
    public class CommentService
    {
        private readonly ICommentRepository _comments;
        private readonly ITaskRepository _tasks;
        private readonly NotificationService _notifications;

        public CommentService(ICommentRepository comments, ITaskRepository tasks, NotificationService notifications)
        {
            _comments = comments;
            _tasks = tasks;
            _notifications = notifications;
        }

        public void AddComment(User current, int taskId, string text)
        {
            var task = _tasks.GetById(taskId);
            if (task == null) throw new InvalidOperationException("Задача не найдена");
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException("Пустой комментарий");

            var c = new Comment
            {
                TaskId = taskId,
                AuthorId = current.Id,
                Text = text,
                CreatedDateTime = DateTime.Now
            };
            _comments.Add(c);

            if (current.Role == UserRole.Manager)
            {
                if (task.ExecutorId != current.Id)
                    _notifications.Create(task.ExecutorId, taskId, "CommentAdded",
                        "Комментарий руководителя к задаче №" + taskId);
            }
            else if (current.Role == UserRole.Employee)
            {
                if (task.ResponsibleManagerId != current.Id)
                    _notifications.Create(task.ResponsibleManagerId, taskId, "CommentAdded",
                        "Комментарий сотрудника к задаче №" + taskId);
            }
        }

        public List<Comment> GetComments(int taskId) { return _comments.GetByTask(taskId); }
    }

    // ===== Сервис администрирования =====
    public class AdminService
    {
        private readonly IUserRepository _users;
        private readonly IManagerAssignmentRepository _assignments;
        private readonly ITaskRepository _tasks;

        public AdminService(IUserRepository users, IManagerAssignmentRepository assignments, ITaskRepository tasks)
        {
            _users = users;
            _assignments = assignments;
            _tasks = tasks;
        }

        public int CreateUser(string fullName, string login, string password, UserRole role, int? managerId, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Заполните все поля");

            if (_users.GetByLogin(login) != null)
                throw new InvalidOperationException("Логин занят");

            var u = new User
            {
                FullName = fullName,
                Login = login,
                PasswordHash = password,
                Role = role,
                ManagerId = managerId,
                IsActive = isActive
            };
            return _users.Add(u);
        }

        public void UpdateUser(User user)
        {
            if (string.IsNullOrWhiteSpace(user.FullName) || string.IsNullOrWhiteSpace(user.Login))
                throw new InvalidOperationException("Заполните все поля");
            _users.Update(user);
        }

        public void AssignManager(int employeeId, int newManagerId, int actorId)
        {
            var employee = _users.GetById(employeeId);
            if (employee == null) throw new InvalidOperationException("Сотрудник не найден");

            int? prev = employee.ManagerId;
            employee.ManagerId = newManagerId;
            employee.UpdatedAt = DateTime.Now;
            _users.Update(employee);

            _assignments.Add(new ManagerAssignment
            {
                EmployeeId = employeeId,
                PreviousManagerId = prev,
                NewManagerId = newManagerId,
                ChangedById = actorId,
                ChangedAt = DateTime.Now
            });
        }

        public void DeactivateUser(int userId)
        {
            var user = _users.GetById(userId);
            if (user == null) throw new InvalidOperationException("Пользователь не найден");
            user.IsActive = false;
            user.UpdatedAt = DateTime.Now;
            _users.Update(user);
        }

        public List<User> GetAll() { return _users.GetAll(); }
        public List<User> GetSubordinates(int managerId) { return _users.GetSubordinates(managerId); }
        public User GetById(int id) { return _users.GetById(id); }
    }
}