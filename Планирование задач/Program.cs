using System;
using System.IO;
using System.Windows.Forms;

namespace TaskPlanner
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "taskplanner.db");

            var facade = new TaskPlanner.Facade.ApplicationFacade(dbPath);
            facade.SeedDefaultUsers();

            while (true)
            {
                // Полный путь к классу формы
                using (var loginForm = new TaskPlanner.UI.LoginForm(facade))
                {
                    if (loginForm.ShowDialog() != DialogResult.OK) return;
                    var user = loginForm.CurrentUser;

                    switch (user.Role)
                    {
                        case TaskPlanner.Domain.UserRole.Manager:
                            Application.Run(new TaskPlanner.UI.ManagerForm(facade, user));
                            break;
                        case TaskPlanner.Domain.UserRole.Employee:
                            Application.Run(new TaskPlanner.UI.EmployeeForm(facade, user));
                            break;
                        case TaskPlanner.Domain.UserRole.Administrator:
                            MessageBox.Show("Форма администратора не реализована.");
                            break;
                    }
                }
            }
        }
    }
}