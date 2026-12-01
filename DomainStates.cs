using System;

namespace TaskPlanner.Domain.States
{
    // ===== Паттерн State =====
    // Базовый интерфейс состояния задачи
    public interface ITaskState
    {
        TaskStatus Status { get; }
        string DisplayName { get; }
        bool CanStart();
        bool CanComplete();
        bool CanCancel();
        bool CanEdit();
        bool CanAddProblem();
        bool CanChangeDeadline();
    }

    public class NewTaskState : ITaskState
    {
        public TaskStatus Status { get { return TaskStatus.New; } }
        public string DisplayName { get { return "Новая"; } }
        public bool CanStart() { return true; }
        public bool CanComplete() { return false; }
        public bool CanCancel() { return true; }
        public bool CanEdit() { return true; }
        public bool CanAddProblem() { return true; }
        public bool CanChangeDeadline() { return true; }
    }

    public class InProgressTaskState : ITaskState
    {
        public TaskStatus Status { get { return TaskStatus.InProgress; } }
        public string DisplayName { get { return "В работе"; } }
        public bool CanStart() { return false; }
        public bool CanComplete() { return true; }
        public bool CanCancel() { return true; }
        public bool CanEdit() { return true; }
        public bool CanAddProblem() { return true; }
        public bool CanChangeDeadline() { return true; }
    }

    public class CompletedTaskState : ITaskState
    {
        public TaskStatus Status { get { return TaskStatus.Completed; } }
        public string DisplayName { get { return "Выполнена"; } }
        public bool CanStart() { return false; }
        public bool CanComplete() { return false; }
        public bool CanCancel() { return false; }
        public bool CanEdit() { return false; }
        public bool CanAddProblem() { return false; }
        public bool CanChangeDeadline() { return false; }
    }

    public class CancelledTaskState : ITaskState
    {
        public TaskStatus Status { get { return TaskStatus.Cancelled; } }
        public string DisplayName { get { return "Отменена"; } }
        public bool CanStart() { return false; }
        public bool CanComplete() { return false; }
        public bool CanCancel() { return false; }
        public bool CanEdit() { return false; }
        public bool CanAddProblem() { return false; }
        public bool CanChangeDeadline() { return false; }
    }

    // ===== Фабрика состояний =====
    public static class TaskStateFactory
    {
        public static ITaskState Create(TaskStatus status)
        {
            switch (status)
            {
                case TaskStatus.New: return new NewTaskState();
                case TaskStatus.InProgress: return new InProgressTaskState();
                case TaskStatus.Completed: return new CompletedTaskState();
                case TaskStatus.Cancelled: return new CancelledTaskState();
                default: throw new ArgumentOutOfRangeException("status");
            }
        }
    }

    // ===== Контекст =====
    public class TaskContext
    {
        private ITaskState _state;

        public TaskContext(TaskStatus status)
        {
            _state = TaskStateFactory.Create(status);
        }

        public ITaskState State { get { return _state; } }

        public void SetState(TaskStatus status)
        {
            _state = TaskStateFactory.Create(status);
        }
    }
}