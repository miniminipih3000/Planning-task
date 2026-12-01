using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TaskPlanner.Domain;
using TaskPlanner.Facade;

namespace TaskPlanner.UI
{
    // ===== Форма авторизации =====
    public class LoginForm : Form
    {
        private readonly ApplicationFacade _facade;
        private TextBox txtLogin;
        private TextBox txtPassword;
        private Button btnLogin;

        public User CurrentUser { get; private set; }

        public LoginForm(ApplicationFacade facade)
        {
            _facade = facade;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Авторизация";
            this.Width = 400;
            this.Height = 220;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            var lblTitle = new Label
            {
                Text = "Вход в систему",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Left = 20,
                Top = 15,
                Width = 350
            };

            var lblLogin = new Label { Text = "Логин:", Left = 20, Top = 60, Width = 100 };
            txtLogin = new TextBox { Left = 130, Top = 57, Width = 220 };

            var lblPass = new Label { Text = "Пароль:", Left = 20, Top = 95, Width = 100 };
            txtPassword = new TextBox { Left = 130, Top = 92, Width = 220, UseSystemPasswordChar = true };

            btnLogin = new Button { Text = "Войти", Left = 130, Top = 130, Width = 220, Height = 32 };
            btnLogin.Click += BtnLogin_Click;

            this.Controls.Add(lblTitle);
            this.Controls.Add(lblLogin);
            this.Controls.Add(txtLogin);
            this.Controls.Add(lblPass);
            this.Controls.Add(txtPassword);
            this.Controls.Add(btnLogin);
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                var user = _facade.Auth.Authenticate(txtLogin.Text.Trim(), txtPassword.Text);
                CurrentUser = user;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    // ===== Базовая форма с общими помощниками =====
    public abstract class BaseForm : Form
    {
        protected readonly ApplicationFacade Facade;
        protected readonly User CurrentUser;

        protected BaseForm(ApplicationFacade facade, User user)
        {
            Facade = facade;
            CurrentUser = user;
        }

        protected static string PriorityText(TaskPriority p)
        {
            switch (p)
            {
                case TaskPriority.Low: return "Низкий";
                case TaskPriority.Medium: return "Средний";
                case TaskPriority.High: return "Высокий";
            }
            return p.ToString();
        }

        protected static string StatusText(TaskStatus s)
        {
            switch (s)
            {
                case TaskStatus.New: return "Новая";
                case TaskStatus.InProgress: return "В работе";
                case TaskStatus.Completed: return "Выполнена";
                case TaskStatus.Cancelled: return "Отменена";
            }
            return s.ToString();
        }

        protected static string DeadlineText(TaskItem t)
        {
            return t.IsActive && t.CurrentDeadline < DateTime.Now ? "Срок истёк" : "Срок не истёк";
        }
    }

    // ===== Форма Руководителя =====
    public class ManagerForm : BaseForm
    {
        private DataGridView gridTasks;
        private DataGridView gridNotifications;
        private ComboBox cmbFilterStatus;
        private ComboBox cmbFilterPriority;
        private ComboBox cmbSort;
        private CheckBox chkOnlyMine;
        private Button btnRefresh;
        private Button btnCreate;
        private Button btnOpen;
        private Button btnMarkRead;

        public ManagerForm(ApplicationFacade facade, User user) : base(facade, user)
        {
            InitializeComponent();
            LoadTasks();
            LoadNotifications();
        }

        private void InitializeComponent()
        {
            this.Text = "Руководитель — " + CurrentUser.FullName;
            this.Width = 1100;
            this.Height = 700;
            this.StartPosition = FormStartPosition.CenterScreen;

            var lblFilter = new Label { Text = "Фильтр статус:", Left = 10, Top = 15, Width = 100 };
            cmbFilterStatus = new ComboBox { Left = 110, Top = 12, Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbFilterStatus.Items.AddRange(new object[] { "Все", "Новая", "В работе", "Выполнена", "Отменена" });
            cmbFilterStatus.SelectedIndex = 0;

            var lblPrio = new Label { Text = "Приоритет:", Left = 260, Top = 15, Width = 80 };
            cmbFilterPriority = new ComboBox { Left = 340, Top = 12, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbFilterPriority.Items.AddRange(new object[] { "Все", "Низкий", "Средний", "Высокий" });
            cmbFilterPriority.SelectedIndex = 0;

            var lblSort = new Label { Text = "Сортировка:", Left = 480, Top = 15, Width = 90 };
            cmbSort = new ComboBox { Left = 570, Top = 12, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSort.Items.AddRange(new object[] { "По сроку", "По приоритету", "По дате создания" });
            cmbSort.SelectedIndex = 0;

            chkOnlyMine = new CheckBox { Text = "Только мои", Left = 750, Top = 12, Width = 120 };

            btnRefresh = new Button { Text = "Обновить", Left = 880, Top = 10, Width = 100, Height = 26 };
            btnRefresh.Click += (s, e) => { LoadTasks(); LoadNotifications(); };

            btnCreate = new Button { Text = "Создать задачу", Left = 10, Top = 45, Width = 150, Height = 30 };
            btnCreate.Click += BtnCreate_Click;

            btnOpen = new Button { Text = "Открыть", Left = 170, Top = 45, Width = 120, Height = 30 };
            btnOpen.Click += BtnOpen_Click;

            gridTasks = new DataGridView
            {
                Left = 10,
                Top = 85,
                Width = 1060,
                Height = 320,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowUserToAddRows = false
            };
            gridTasks.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) BtnOpen_Click(s, e); };

            var lblNotif = new Label { Text = "Уведомления:", Left = 10, Top = 415, Width = 200, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            btnMarkRead = new Button { Text = "Отметить прочитанным", Left = 200, Top = 410, Width = 200, Height = 26 };
            btnMarkRead.Click += BtnMarkRead_Click;

            gridNotifications = new DataGridView
            {
                Left = 10,
                Top = 440,
                Width = 1060,
                Height = 200,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowUserToAddRows = false
            };

            this.Controls.AddRange(new Control[] {
                lblFilter, cmbFilterStatus,
                lblPrio, cmbFilterPriority,
                lblSort, cmbSort, chkOnlyMine,
                btnRefresh, btnCreate, btnOpen,
                gridTasks, lblNotif, btnMarkRead, gridNotifications
            });

            cmbFilterStatus.SelectedIndexChanged += (s, e) => ApplyFilters();
            cmbFilterPriority.SelectedIndexChanged += (s, e) => ApplyFilters();
            cmbSort.SelectedIndexChanged += (s, e) => ApplyFilters();
            chkOnlyMine.CheckedChanged += (s, e) => LoadTasks();
        }

        private void LoadTasks()
        {
            List<TaskItem> tasks = Facade.GetTasksForManager(CurrentUser.Id);

            if (chkOnlyMine.Checked)
                tasks = tasks.Where(t => t.CreatorId == CurrentUser.Id || t.ExecutorId == CurrentUser.Id).ToList();

            var view = tasks.Select(t => new TaskViewRow(t)).ToList();
            gridTasks.DataSource = view;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (!(gridTasks.DataSource is List<TaskViewRow> src)) return;

            var result = src.AsEnumerable();

            if (cmbFilterStatus.SelectedIndex > 0)
            {
                TaskStatus st = (TaskStatus)(cmbFilterStatus.SelectedIndex - 1);
                result = result.Where(t => t.Raw.Status == st);
            }

            if (cmbFilterPriority.SelectedIndex > 0)
            {
                TaskPriority pr = (TaskPriority)(cmbFilterPriority.SelectedIndex - 1);
                result = result.Where(t => t.Raw.Priority == pr);
            }

            var list = result.ToList();
            if (cmbSort.SelectedIndex == 0)
                list = list.OrderBy(t => t.Raw.CurrentDeadline).ToList();
            else if (cmbSort.SelectedIndex == 1)
                list = list.OrderByDescending(t => t.Raw.Priority).ToList();
            else
                list = list.OrderByDescending(t => t.Raw.CreatedDateTime).ToList();

            gridTasks.DataSource = list;
        }

        private void LoadNotifications()
        {
            var notifs = Facade.GetNotifications(CurrentUser.Id);
            gridNotifications.DataSource = notifs.Select(n => new NotificationViewRow(n)).ToList();
        }

        private void BtnMarkRead_Click(object sender, EventArgs e)
        {
            if (gridNotifications.CurrentRow == null) return;
            var row = gridNotifications.CurrentRow.DataBoundItem as NotificationViewRow;
            if (row == null) return;
            if (row.Raw.State == NotificationState.New)
            {
                Facade.MarkNotificationRead(row.Raw.Id);
                LoadNotifications();
            }
        }

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            using (var dlg = new TaskEditForm(Facade, CurrentUser, null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadTasks();
            }
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            if (gridTasks.CurrentRow == null) return;
            var row = gridTasks.CurrentRow.DataBoundItem as TaskViewRow;
            if (row == null) return;

            using (var dlg = new TaskCardForm(Facade, CurrentUser, row.Raw.Id))
            {
                dlg.ShowDialog(this);
            }
            LoadTasks();
            LoadNotifications();
        }
    }

    // ===== Форма Сотрудника =====
    public class EmployeeForm : BaseForm
    {
        private DataGridView gridTasks;
        private DataGridView gridNotifications;
        private Button btnRefresh;
        private Button btnOpen;

        public EmployeeForm(ApplicationFacade facade, User user) : base(facade, user)
        {
            InitializeComponent();
            LoadTasks();
            LoadNotifications();
        }

        private void InitializeComponent()
        {
            this.Text = "Сотрудник — " + CurrentUser.FullName;
            this.Width = 1050;
            this.Height = 680;
            this.StartPosition = FormStartPosition.CenterScreen;

            btnRefresh = new Button { Text = "Обновить", Left = 10, Top = 10, Width = 120, Height = 28 };
            btnRefresh.Click += (s, e) => { LoadTasks(); LoadNotifications(); };

            btnOpen = new Button { Text = "Открыть", Left = 140, Top = 10, Width = 120, Height = 28 };
            btnOpen.Click += BtnOpen_Click;

            var lblMy = new Label { Text = "Мои задачи:", Left = 10, Top = 45, Width = 200, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            gridTasks = new DataGridView
            {
                Left = 10,
                Top = 70,
                Width = 1010,
                Height = 320,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowUserToAddRows = false
            };
            gridTasks.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) BtnOpen_Click(s, e); };

            var lblNotif = new Label { Text = "Уведомления:", Left = 10, Top = 400, Width = 200, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            gridNotifications = new DataGridView
            {
                Left = 10,
                Top = 425,
                Width = 1010,
                Height = 210,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AllowUserToAddRows = false
            };

            this.Controls.AddRange(new Control[] {
                btnRefresh, btnOpen, lblMy, gridTasks, lblNotif, gridNotifications
            });
        }

        private void LoadTasks()
        {
            var tasks = Facade.GetTasksForEmployee(CurrentUser.Id);
            gridTasks.DataSource = tasks.Select(t => new TaskViewRow(t)).ToList();
        }

        private void LoadNotifications()
        {
            var notifs = Facade.GetNotifications(CurrentUser.Id);
            gridNotifications.DataSource = notifs.Select(n => new NotificationViewRow(n)).ToList();
        }

        private void BtnOpen_Click(object sender, EventArgs e)
        {
            if (gridTasks.CurrentRow == null) return;
            var row = gridTasks.CurrentRow.DataBoundItem as TaskViewRow;
            if (row == null) return;

            using (var dlg = new TaskCardForm(Facade, CurrentUser, row.Raw.Id))
            {
                dlg.ShowDialog(this);
            }
            LoadTasks();
            LoadNotifications();
        }
    }

    // ===== Форма карточки задачи =====
    public class TaskCardForm : BaseForm
    {
        private readonly int _taskId;
        private TaskItem _task;

        private Label lblInfo;
        private TextBox txtComments;
        private ListBox lstComments;
        private ListBox lstProblems;
        private ListBox lstHistory;
        private Button btnStart;
        private Button btnComplete;
        private Button btnCancel;
        private Button btnEdit;
        private Button btnAddComment;
        private Button btnAddProblem;
        private Button btnResolveProblem;
        private Button btnChangeDeadline;
        private Button btnCreateCorrection;
        private Button btnClose;

        public TaskCardForm(ApplicationFacade facade, User user, int taskId) : base(facade, user)
        {
            _taskId = taskId;
            InitializeComponent();
            LoadTask();
        }

        private void InitializeComponent()
        {
            this.Text = "Карточка задачи";
            this.Width = 1000;
            this.Height = 720;
            this.StartPosition = FormStartPosition.CenterParent;

            lblInfo = new Label
            {
                Left = 10,
                Top = 10,
                Width = 960,
                Height = 130,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(5)
            };

            btnStart = new Button { Text = "Начать выполнение", Left = 10, Top = 150, Width = 150, Height = 30 };
            btnStart.Click += (s, e) => DoAction(() => { Facade.Tasks.StartTask(CurrentUser, _taskId); });

            btnComplete = new Button { Text = "Завершить", Left = 170, Top = 150, Width = 130, Height = 30 };
            btnComplete.Click += (s, e) => DoAction(() => {
                Facade.Tasks.CompleteTask(CurrentUser, _taskId, new ProblemRepositoryProxy(Facade));
            });

            btnCancel = new Button { Text = "Отменить", Left = 310, Top = 150, Width = 130, Height = 30 };
            btnCancel.Click += BtnCancel_Click;

            btnEdit = new Button { Text = "Редактировать", Left = 450, Top = 150, Width = 130, Height = 30 };
            btnEdit.Click += BtnEdit_Click;

            btnChangeDeadline = new Button { Text = "Изменить срок", Left = 590, Top = 150, Width = 130, Height = 30 };
            btnChangeDeadline.Click += BtnChangeDeadline_Click;

            btnAddProblem = new Button { Text = "Сообщить о проблеме", Left = 730, Top = 150, Width = 150, Height = 30 };
            btnAddProblem.Click += BtnAddProblem_Click;

            btnResolveProblem = new Button { Text = "Решить проблему", Left = 890, Top = 150, Width = 80, Height = 30 };
            btnResolveProblem.Click += BtnResolveProblem_Click;

            var lblComments = new Label { Text = "Комментарии:", Left = 10, Top = 195, Width = 200, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            lstComments = new ListBox { Left = 10, Top = 220, Width = 470, Height = 150 };

            txtComments = new TextBox { Left = 10, Top = 380, Width = 360, Height = 25 };
            btnAddComment = new Button { Text = "Добавить", Left = 380, Top = 378, Width = 100, Height = 28 };
            btnAddComment.Click += BtnAddComment_Click;

            var lblProblems = new Label { Text = "Проблемы:", Left = 500, Top = 195, Width = 200, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            lstProblems = new ListBox { Left = 500, Top = 220, Width = 470, Height = 150 };

            var lblHistory = new Label { Text = "История:", Left = 10, Top = 420, Width = 200, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            lstHistory = new ListBox { Left = 10, Top = 445, Width = 960, Height = 150 };

            btnCreateCorrection = new Button { Text = "Создать задачу на исправление", Left = 10, Top = 605, Width = 240, Height = 30 };
            btnCreateCorrection.Click += BtnCreateCorrection_Click;

            btnClose = new Button { Text = "Закрыть", Left = 860, Top = 605, Width = 110, Height = 30 };
            btnClose.Click += (s, e) => this.Close();

            this.Controls.AddRange(new Control[] {
                lblInfo,
                btnStart, btnComplete, btnCancel, btnEdit,
                btnChangeDeadline, btnAddProblem, btnResolveProblem,
                lblComments, lstComments, txtComments, btnAddComment,
                lblProblems, lstProblems,
                lblHistory, lstHistory,
                btnCreateCorrection, btnClose
            });
        }

        // Прокси-обёртка, чтобы передать проблемный репозиторий в сервис задач
        private class ProblemRepositoryProxy : Data.IProblemRepository
        {
            private readonly ApplicationFacade _f;
            public ProblemRepositoryProxy(ApplicationFacade f) { _f = f; }
            public Problem GetById(int id) { return _f.GetActiveProblem(id); }
            public List<Problem> GetByTask(int taskId) { return _f.GetProblems(taskId); }
            public Problem GetActiveByTask(int taskId) { return _f.GetActiveProblem(taskId); }
            public int Add(Problem p) { throw new NotSupportedException(); }
            public void Update(Problem p) { throw new NotSupportedException(); }
        }

        private void LoadTask()
        {
            _task = Facade.GetTask(_taskId);
            if (_task == null) { this.Close(); return; }

            var executor = Facade.GetUser(_task.ExecutorId);
            var manager = Facade.GetUser(_task.ResponsibleManagerId);
            var creator = Facade.GetUser(_task.CreatorId);

            string info =
                "№" + _task.Id + ": " + _task.Title + Environment.NewLine +
                "Описание: " + _task.Description + Environment.NewLine +
                "Статус: " + StatusText(_task.Status) + "   |   Срок: " + DeadlineText(_task) + Environment.NewLine +
                "Приоритет: " + PriorityText(_task.Priority) + Environment.NewLine +
                "Первоначальный срок: " + _task.OriginalDeadline.ToString("g") +
                "   |   Текущий срок: " + _task.CurrentDeadline.ToString("g") + Environment.NewLine +
                "Исполнитель: " + (executor != null ? executor.FullName : "?") +
                "   |   Руководитель: " + (manager != null ? manager.FullName : "?") + Environment.NewLine +
                "Создатель: " + (creator != null ? creator.FullName : "?") +
                "   |   Создана: " + _task.CreatedDateTime.ToString("g") +
                (_task.CompletionDateTime.HasValue ? "   |   Выполнена: " + _task.CompletionDateTime.Value.ToString("g") : "") +
                (string.IsNullOrEmpty(_task.CancellationReason) ? "" : "   |   Причина отмены: " + _task.CancellationReason);

            lblInfo.Text = info;

            lstComments.Items.Clear();
            foreach (var c in Facade.GetComments(_taskId))
            {
                var author = Facade.GetUser(c.AuthorId);
                lstComments.Items.Add("[" + c.CreatedDateTime.ToString("g") + "] " +
                    (author != null ? author.FullName : "?") + ": " + c.Text);
            }

            lstProblems.Items.Clear();
            foreach (var p in Facade.GetProblems(_taskId))
            {
                var reporter = Facade.GetUser(p.ReporterId);
                lstProblems.Items.Add("#" + p.Id + " [" + p.State + "] " + p.ReportedAt.ToString("g") +
                    " от " + (reporter != null ? reporter.FullName : "?") + ": " + p.Text);
            }

            lstHistory.Items.Clear();
            foreach (var h in Facade.GetHistory(_taskId))
            {
                var actor = Facade.GetUser(h.ActorId);
                lstHistory.Items.Add("[" + h.ChangedAt.ToString("g") + "] " +
                    (actor != null ? actor.FullName : "?") + " — " + h.ActionType +
                    (h.OldValue != null ? " (" + h.OldValue + " → " + (h.NewValue ?? "—") + ")" : "") +
                    (h.Description != null ? " : " + h.Description : ""));
            }

            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool isEmployee = CurrentUser.Role == UserRole.Employee;
            bool isManager = CurrentUser.Role == UserRole.Manager;

            bool isExecutor = _task.ExecutorId == CurrentUser.Id;
            bool isRespManager = _task.ResponsibleManagerId == CurrentUser.Id;

            var state = Domain.States.TaskStateFactory.Create(_task.Status);

            btnStart.Enabled = isEmployee && isExecutor && _task.Status == TaskStatus.New;
            btnComplete.Enabled = isEmployee && isExecutor && _task.Status == TaskStatus.InProgress
                && Facade.GetActiveProblem(_taskId) == null;
            btnCancel.Enabled = isManager && isRespManager && _task.IsActive;
            btnEdit.Enabled = isManager && isRespManager && _task.IsActive;
            btnChangeDeadline.Enabled = _task.IsActive && (isExecutor || (isManager && isRespManager));
            btnAddProblem.Enabled = isEmployee && isExecutor && _task.IsActive;
            btnResolveProblem.Enabled = isManager && isRespManager &&
                Facade.GetActiveProblem(_taskId) != null;
            btnAddComment.Enabled = _task.Status != TaskStatus.Cancelled &&
                (isExecutor || isRespManager || isManager);
            btnCreateCorrection.Enabled = isManager && isRespManager && _task.Status == TaskStatus.Completed;
        }

        private void DoAction(Action action)
        {
            try
            {
                action();
                LoadTask();
                MessageBox.Show("Операция выполнена.", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            string reason = PromptInput.Show("Введите причину отмены:", "Отмена задачи");
            if (string.IsNullOrWhiteSpace(reason)) return;
            DoAction(() => Facade.Tasks.CancelTask(CurrentUser, _taskId, reason));
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (_task.Status == TaskStatus.New || _task.Status == TaskStatus.InProgress)
            {
                using (var dlg = new TaskEditForm(Facade, CurrentUser, _task))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK) LoadTask();
                }
            }
        }

        private void BtnChangeDeadline_Click(object sender, EventArgs e)
        {
            string s = PromptInput.Show("Новый срок (формат: yyyy-MM-dd HH:mm):",
                "Изменение срока", _task.CurrentDeadline.AddDays(1).ToString("yyyy-MM-dd HH:mm"));
            if (string.IsNullOrWhiteSpace(s)) return;

            DateTime dt;
            if (!DateTime.TryParse(s, out dt))
            {
                MessageBox.Show("Некорректная дата", "Ошибка");
                return;
            }
            DoAction(() => Facade.Tasks.ChangeDeadline(CurrentUser, _taskId, dt));
        }

        private void BtnAddProblem_Click(object sender, EventArgs e)
        {
            string text = PromptInput.Show("Опишите проблему:", "Проблема");
            if (string.IsNullOrWhiteSpace(text)) return;
            DoAction(() => Facade.Problems.ReportProblem(CurrentUser, _taskId, text));
        }

        private void BtnResolveProblem_Click(object sender, EventArgs e)
        {
            var active = Facade.GetActiveProblem(_taskId);
            if (active == null) { MessageBox.Show("Нет активной проблемы"); return; }
            DoAction(() => Facade.Problems.ResolveProblem(CurrentUser, active.Id));
        }

        private void BtnAddComment_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtComments.Text)) return;
            DoAction(() =>
            {
                Facade.Comments.AddComment(CurrentUser, _taskId, txtComments.Text);
                txtComments.Text = "";
            });
        }

        private void BtnCreateCorrection_Click(object sender, EventArgs e)
        {
            using (var dlg = new CorrectionTaskForm(Facade, CurrentUser, _taskId))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    MessageBox.Show("Задача на исправление создана", "Успех");
                }
            }
        }
    }

    // ===== Форма создания/редактирования задачи =====
    public class TaskEditForm : BaseForm
    {
        private readonly TaskItem _editing;
        private TextBox txtTitle;
        private TextBox txtDescription;
        private DateTimePicker dtDeadline;
        private ComboBox cmbPriority;
        private ComboBox cmbExecutor;

        public TaskEditForm(ApplicationFacade facade, User user, TaskItem editing)
            : base(facade, user)
        {
            _editing = editing;
            InitializeComponent();
            if (_editing != null) FillFields();
        }

        private void InitializeComponent()
        {
            this.Text = _editing == null ? "Создание задачи" : "Редактирование задачи";
            this.Width = 520;
            this.Height = 430;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            var lblTitle = new Label { Text = "Название:", Left = 15, Top = 15, Width = 100 };
            txtTitle = new TextBox { Left = 130, Top = 12, Width = 350 };

            var lblDesc = new Label { Text = "Описание:", Left = 15, Top = 50, Width = 100 };
            txtDescription = new TextBox
            {
                Left = 130,
                Top = 47,
                Width = 350,
                Height = 100,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical
            };

            var lblDeadline = new Label { Text = "Срок:", Left = 15, Top = 160, Width = 100 };
            dtDeadline = new DateTimePicker
            {
                Left = 130,
                Top = 157,
                Width = 350,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd HH:mm",
                ShowUpDown = true,
                Value = DateTime.Now.AddDays(1)
            };

            var lblPrio = new Label { Text = "Приоритет:", Left = 15, Top = 195, Width = 100 };
            cmbPriority = new ComboBox
            {
                Left = 130,
                Top = 192,
                Width = 350,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbPriority.Items.AddRange(new object[] { "Низкий", "Средний", "Высокий" });
            cmbPriority.SelectedIndex = 1;

            var lblExec = new Label { Text = "Исполнитель:", Left = 15, Top = 230, Width = 100 };
            cmbExecutor = new ComboBox
            {
                Left = 130,
                Top = 227,
                Width = 350,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            FillExecutors();

            var btnOk = new Button { Text = "Сохранить", Left = 130, Top = 275, Width = 150, Height = 32 };
            btnOk.Click += BtnOk_Click;

            var btnCancel = new Button { Text = "Отмена", Left = 290, Top = 275, Width = 150, Height = 32 };
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] {
                lblTitle, txtTitle, lblDesc, txtDescription,
                lblDeadline, dtDeadline, lblPrio, cmbPriority,
                lblExec, cmbExecutor, btnOk, btnCancel
            });
        }

        private void FillExecutors()
        {
            cmbExecutor.Items.Clear();
            cmbExecutor.Items.Add(CurrentUser); // можно назначить себя
            foreach (var u in Facade.GetSubordinates(CurrentUser.Id))
                cmbExecutor.Items.Add(u);
            cmbExecutor.DisplayMember = "FullName";
            cmbExecutor.SelectedIndex = 0;
        }

        private void FillFields()
        {
            txtTitle.Text = _editing.Title;
            txtDescription.Text = _editing.Description;
            dtDeadline.Value = _editing.CurrentDeadline;
            cmbPriority.SelectedIndex = (int)_editing.Priority;

            for (int i = 0; i < cmbExecutor.Items.Count; i++)
            {
                var u = cmbExecutor.Items[i] as User;
                if (u != null && u.Id == _editing.ExecutorId)
                {
                    cmbExecutor.SelectedIndex = i;
                    break;
                }
            }
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                var exec = cmbExecutor.SelectedItem as User;
                if (exec == null)
                    throw new InvalidOperationException("Выберите исполнителя");

                if (_editing == null)
                {
                    Facade.Tasks.CreateTask(CurrentUser, exec.Id, txtTitle.Text, txtDescription.Text,
                        dtDeadline.Value, (TaskPriority)cmbPriority.SelectedIndex, new UserRepoProxy(Facade));
                }
                else
                {
                    var upd = new TaskItem
                    {
                        Id = _editing.Id,
                        Title = txtTitle.Text,
                        Description = txtDescription.Text,
                        ExecutorId = exec.Id,
                        Priority = (TaskPriority)cmbPriority.SelectedIndex,
                        CurrentDeadline = dtDeadline.Value
                    };
                    Facade.Tasks.EditTask(CurrentUser, upd, new UserRepoProxy(Facade));
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private class UserRepoProxy : Data.IUserRepository
        {
            private readonly ApplicationFacade _f;
            public UserRepoProxy(ApplicationFacade f) { _f = f; }
            public User GetById(int id) { return _f.GetUser(id); }
            public User GetByLogin(string login) { return null; }
            public List<User> GetAll() { return _f.GetAllUsers(); }
            public List<User> GetSubordinates(int managerId) { return _f.GetSubordinates(managerId); }
            public int Add(User user) { throw new NotSupportedException(); }
            public void Update(User user) { throw new NotSupportedException(); }
        }
    }

    // ===== Форма создания задачи на исправление =====
    public class CorrectionTaskForm : BaseForm
    {
        private readonly int _sourceId;
        private TextBox txtTitle;
        private DateTimePicker dtDeadline;
        private ComboBox cmbPriority;
        private ComboBox cmbExecutor;

        public CorrectionTaskForm(ApplicationFacade facade, User user, int sourceId)
            : base(facade, user)
        {
            _sourceId = sourceId;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Задача на исправление по задаче №" + _sourceId;
            this.Width = 500;
            this.Height = 330;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            var lblTitle = new Label { Text = "Название:", Left = 15, Top = 15, Width = 100 };
            txtTitle = new TextBox
            {
                Left = 130,
                Top = 12,
                Width = 330,
                Text = "Исправление результата по задаче №" + _sourceId
            };

            var lblDeadline = new Label { Text = "Срок:", Left = 15, Top = 55, Width = 100 };
            dtDeadline = new DateTimePicker
            {
                Left = 130,
                Top = 52,
                Width = 330,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "yyyy-MM-dd HH:mm",
                Value = DateTime.Now.AddDays(3)
            };

            var lblPrio = new Label { Text = "Приоритет:", Left = 15, Top = 95, Width = 100 };
            cmbPriority = new ComboBox
            {
                Left = 130,
                Top = 92,
                Width = 330,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbPriority.Items.AddRange(new object[] { "Низкий", "Средний", "Высокий" });
            cmbPriority.SelectedIndex = 1;

            var lblExec = new Label { Text = "Исполнитель:", Left = 15, Top = 135, Width = 100 };
            cmbExecutor = new ComboBox
            {
                Left = 130,
                Top = 132,
                Width = 330,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbExecutor.Items.Add(CurrentUser);
            foreach (var u in Facade.GetSubordinates(CurrentUser.Id))
                cmbExecutor.Items.Add(u);
            cmbExecutor.DisplayMember = "FullName";
            cmbExecutor.SelectedIndex = 0;

            var btnOk = new Button { Text = "Создать", Left = 130, Top = 180, Width = 150, Height = 32 };
            btnOk.Click += BtnOk_Click;

            var btnCancel = new Button { Text = "Отмена", Left = 290, Top = 180, Width = 170, Height = 32 };
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;

            this.Controls.AddRange(new Control[] {
                lblTitle, txtTitle, lblDeadline, dtDeadline,
                lblPrio, cmbPriority, lblExec, cmbExecutor,
                btnOk, btnCancel
            });
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                var exec = cmbExecutor.SelectedItem as User;
                if (exec == null) throw new InvalidOperationException("Выберите исполнителя");

                Facade.Tasks.CreateCorrectionTask(CurrentUser, _sourceId, exec.Id,
                    txtTitle.Text, dtDeadline.Value, (TaskPriority)cmbPriority.SelectedIndex,
                    new UserRepoProxy(Facade));

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private class UserRepoProxy : Data.IUserRepository
        {
            private readonly ApplicationFacade _f;
            public UserRepoProxy(ApplicationFacade f) { _f = f; }
            public User GetById(int id) { return _f.GetUser(id); }
            public User GetByLogin(string login) { return null; }
            public List<User> GetAll() { return _f.GetAllUsers(); }
            public List<User> GetSubordinates(int managerId) { return _f.GetSubordinates(managerId); }
            public int Add(User user) { throw new NotSupportedException(); }
            public void Update(User user) { throw new NotSupportedException(); }
        }
    }

    // ===== Вспомогательное окно ввода =====
    public static class PromptInput
    {
        public static string Show(string prompt, string title, string defaultValue = "")
        {
            using (var form = new Form())
            {
                form.Text = title;
                form.Width = 500;
                form.Height = 160;
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;

                var lbl = new Label { Text = prompt, Left = 10, Top = 10, Width = 460 };
                var txt = new TextBox { Left = 10, Top = 35, Width = 460, Text = defaultValue };
                var ok = new Button { Text = "OK", Left = 300, Top = 70, Width = 80, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Отмена", Left = 390, Top = 70, Width = 80, DialogResult = DialogResult.Cancel };

                form.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
                form.AcceptButton = ok;
                form.CancelButton = cancel;

                return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
            }
        }
    }

    // ===== Вспомогательные строки для DataGridView =====
    public class TaskViewRow
    {
        public TaskItem Raw { get; set; }

        public TaskViewRow(TaskItem t) { Raw = t; }

        public int Id { get { return Raw.Id; } }
        public string Title { get { return Raw.Title; } }
        public string Status { get { return StatusText(); } }
        public string Priority { get { return PriorityText(); } }
        public string Deadline { get { return Raw.CurrentDeadline.ToString("g"); } }
        public string DeadlineState { get { return DeadlineText(); } }
        public string Created { get { return Raw.CreatedDateTime.ToString("g"); } }
        public bool HasProblem { get; set; }

        private string StatusText()
        {
            switch (Raw.Status)
            {
                case TaskStatus.New: return "Новая";
                case TaskStatus.InProgress: return "В работе";
                case TaskStatus.Completed: return "Выполнена";
                case TaskStatus.Cancelled: return "Отменена";
            }
            return "";
        }

        private string PriorityText()
        {
            switch (Raw.Priority)
            {
                case TaskPriority.Low: return "Низкий";
                case TaskPriority.Medium: return "Средний";
                case TaskPriority.High: return "Высокий";
            }
            return "";
        }

        private string DeadlineText()
        {
            return Raw.IsActive && Raw.CurrentDeadline < DateTime.Now ? "Срок истёк" : "Срок не истёк";
        }
    }

    public class NotificationViewRow
    {
        public Notification Raw { get; set; }
        public NotificationViewRow(Notification n) { Raw = n; }

        public int Id { get { return Raw.Id; } }
        public string EventType { get { return Raw.EventType; } }
        public string Text { get { return Raw.Text; } }
        public string Created { get { return Raw.CreatedDateTime.ToString("g"); } }
        public string State { get { return Raw.State == NotificationState.New ? "Новое" : "Прочитано"; } }
    }
}