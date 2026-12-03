using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using UP02.Helpers;
using UP02.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UP02
{
    public partial class OrdersWindow : Window
    {
        private OrderEditWindow? _activeOrderEditWindow = null;

        public OrdersWindow()
        {
            InitializeComponent();
            ConfigureInterfaceByRole();
            LoadOrders();
        }

        private void ConfigureInterfaceByRole()
        {
            UserFullNameTextBlock.Text = AppSession.GetUserFullName();

            if (AppSession.CurrentUser?.Role == 1)
            {
                AddOrderButton.Visibility = Visibility.Visible;
                DeleteOrderButton.Visibility = Visibility.Visible;
                AdminHintTextBlock.Visibility = Visibility.Visible;
            }
        }

        public void LoadOrders()
        {
            try
            {
                using Up02Context context = new Up02Context();
                List<Order> orders = context.Orders
                    .Include(o => o.Status)
                    .Include(o => o.PickupPoint)
                        .ThenInclude(pp => pp.City)
                    .Include(o => o.PickupPoint)
                        .ThenInclude(pp => pp.Street)
                    .Include(o => o.PickupPoint)
                        .ThenInclude(pp => pp.Building)
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                    .OrderBy(o => o.Id)
                    .ToList();

                List<OrderCardModel> cards = orders
                    .Select(o => new OrderCardModel(o))
                    .ToList();

                OrdersListBox.ItemsSource = cards;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки списка заказов:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            OpenOrderEditWindow(null);
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (AppSession.CurrentUser?.Role != 1)
            {
                return;
            }

            if (OrdersListBox.SelectedItem is OrderCardModel selectedOrder)
            {
                OpenOrderEditWindow(selectedOrder.Id);
            }
        }

        private void OpenOrderEditWindow(int? orderId)
        {
            if (_activeOrderEditWindow != null)
            {
                MessageBox.Show("Окно добавления или редактирования заказа уже открыто.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _activeOrderEditWindow.Activate();
                return;
            }

            _activeOrderEditWindow = new OrderEditWindow(orderId);
            _activeOrderEditWindow.Closed += (s, args) =>
            {
                _activeOrderEditWindow = null;
                LoadOrders();
            };
            _activeOrderEditWindow.Show();
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListBox.SelectedItem is not OrderCardModel selectedOrder)
            {
                MessageBox.Show("Выберите заказ из списка для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить заказ №{selectedOrder.Id}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using Up02Context context = new Up02Context();
                Order? orderToDelete = context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefault(o => o.Id == selectedOrder.Id);

                if (orderToDelete != null)
                {
                    context.OrderItems.RemoveRange(orderToDelete.OrderItems);
                    context.Orders.Remove(orderToDelete);
                    context.SaveChanges();

                    MessageBox.Show("Заказ успешно удален.");
                    LoadOrders();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении заказа");
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _activeOrderEditWindow?.Close();
            ProductsWindow productsWindow = new ProductsWindow();
            productsWindow.Show();
            this.Close();
        }
    }
}
