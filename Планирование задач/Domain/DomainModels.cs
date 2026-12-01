using System;
using System.Collections.Generic;

namespace TaskPlanner.Domain
{
    // ===== Перечисления =====
    public enum UserRole
    {
        Administrator,
        Manager,
        Employee
    }

    public enum TaskStatus
    {
        New,
        InProgress,
        Completed,
        Cancelled
    }

    public enum TaskPriority
    {
        Low,
        Medium,
        High
    }

    public enum ProblemState
    {
        RequiresAttention,
        Resolved
    }

    public enum NotificationState
    {
        New,
        Read
    }

    // ===== Пользователь =====
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }
        public int? ManagerId { get; set; } // текущий руководитель сотрудника
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }

        public User()
        {
            IsActive = true;
            CreatedAt = DateTime.Now;
        }

        public bool IsManager
        {
            get { return Role == UserRole.Manager; }
        }

        public bool IsEmployee
        {
            get { return Role == UserRole.Employee; }
        }

        public bool IsAdmin
        {
            get { return Role == UserRole.Administrator; }
        }
    }

    // ===== Задача =====
    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int CreatorId { get; set; }
        public int ResponsibleManagerId { get; set; }
        public int ExecutorId { get; set; }
        public DateTime CreatedDateTime { get; set; }
        public DateTime OriginalDeadline { get; set; }
        public DateTime CurrentDeadline { get; set; }
        public TaskPriority Priority { get; set; }
        public TaskStatus Status { get; set; }
        public DateTime? CompletionDateTime { get; set; }
        public string CancellationReason { get; set; }
        public int? OriginalTaskId { get; set; } // ссылка на исходную задачу (для задач на исправление)

        public TaskItem()
        {
            CreatedDateTime = DateTime.Now;
            Status = TaskStatus.New;
        }

        public bool IsActive
        {
            get { return Status == TaskStatus.New || Status == TaskStatus.InProgress; }
        }

        public bool IsClosed
        {
            get { return Status == TaskStatus.Completed || Status == TaskStatus.Cancelled; }
        }

        public bool IsDeadlineExpired
        {
            get { return CurrentDeadline < DateTime.Now && IsActive; }
        }
    }

    // ===== Проблема =====
    public class Problem
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public int ReporterId { get; set; }
        public string Text { get; set; }
        public DateTime ReportedAt { get; set; }
        public ProblemState State { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public int? ResolverId { get; set; }

        public Problem()
        {
            ReportedAt = DateTime.Now;
            State = ProblemState.RequiresAttention;
        }

        public bool IsActive
        {
            get { return State == ProblemState.RequiresAttention; }
        }
    }

    // ===== Комментарий =====
    public class Comment
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public int AuthorId { get; set; }
        public string Text { get; set; }
        public DateTime CreatedDateTime { get; set; }

        public Comment()
        {
            CreatedDateTime = DateTime.Now;
        }
    }

    // ===== История изменений =====
    public class HistoryEntry
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public int ActorId { get; set; }
        public string ActionType { get; set; }
        public DateTime ChangedAt { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string Description { get; set; }

        public HistoryEntry()
        {
            ChangedAt = DateTime.Now;
        }
    }

    // ===== Уведомление =====
    public class Notification
    {
        public int Id { get; set; }
        public int RecipientId { get; set; }
        public int? RelatedTaskId { get; set; }
        public string EventType { get; set; }
        public string Text { get; set; }
        public DateTime CreatedDateTime { get; set; }
        public NotificationState State { get; set; }

        public Notification()
        {
            CreatedDateTime = DateTime.Now;
            State = NotificationState.New;
        }
    }

    // ===== История назначения руководителя =====
    public class ManagerAssignment
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public int? PreviousManagerId { get; set; }
        public int NewManagerId { get; set; }
        public DateTime ChangedAt { get; set; }
        public int ChangedById { get; set; }

        public ManagerAssignment()
        {
            ChangedAt = DateTime.Now;
        }
    }

    // ===== История срока =====
    public class DeadlineHistory
    {
        public int Id { get; set; }
        public int TaskId { get; set; }
        public DateTime PreviousDeadline { get; set; }
        public DateTime NewDeadline { get; set; }
        public int ChangedById { get; set; }
        public DateTime ChangedAt { get; set; }

        public DeadlineHistory()
        {
            ChangedAt = DateTime.Now;
        }
    }
}