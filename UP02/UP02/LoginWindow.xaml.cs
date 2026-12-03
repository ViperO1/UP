using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using UP02.Helpers;
using UP02.Models;

namespace UP02
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Пожалуйста, заполните оба поля: логин и пароль.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                using Up02Context context = new Up02Context();
                User? user = context.Users
                    .Include(u => u.RoleNavigation)
                    .FirstOrDefault(u => u.Login == login && u.Password == password);

                if (user != null)
                {
                    AppSession.CurrentUser = user;
                    OpenProductsWindow();
                }
                else
                {
                    MessageBox.Show(
                        "Неверный логин или пароль. Проверьте правильность введенных данных и повторите попытку.",
                        "Ошибка авторизации",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при подключении к базе данных:\n{ex.Message}",
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            OpenProductsWindow();
        }

        private void OpenProductsWindow()
        {
            ProductsWindow productsWindow = new ProductsWindow();
            productsWindow.Show();
            this.Close();
        }
    }
}
