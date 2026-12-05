using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Data.Entity;

namespace BikeDrive;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        string login = LoginBox.Text.Trim();
        string password = PasswordBox.Password;

        if (login == "" || password == "")
        {
            MessageBox.Show("Введите логин и пароль. Если у вас нет учётной записи, нажмите «Войти как гость».", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var db = Core.Context;
            var user = db.Users
                .Include(u => u.Roles)
                .FirstOrDefault(u => u.Login == login && u.Password == password);

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль. Проверьте раскладку клавиатуры и попробуйте ещё раз.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                PasswordBox.Clear();
                return;
            }

            App.CurrentUser = user;
            OpenProducts();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось подключиться к базе данных. Проверьте, что SQL Server запущен " +
                                    "и в App.config указана правильная строка подключения «BikeDriveEntities».\n\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void GuestButton_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        OpenProducts();
    }

    private void OpenProducts()
    {
        var productsWindow = new ProductsWindow();
        productsWindow.Show();
        Close();
    }
}
