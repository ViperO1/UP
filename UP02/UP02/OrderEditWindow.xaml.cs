using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using Microsoft.EntityFrameworkCore;
using UP02.Models;

namespace UP02
{
    public partial class OrderEditWindow : Window
    {
        private readonly int? _orderId;

        public OrderEditWindow(int? orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            LoadComboBoxes();

            if (_orderId.HasValue)
            {
                this.Title = "Редактирование заказа";
                IdPanel.Visibility = Visibility.Visible;
                LoadOrderData(_orderId.Value);
            }
            else
            {
                this.Title = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(5);
                using Up02Context context = new Up02Context();
                int nextCode = context.Orders.Any() ? context.Orders.Max(o => o.PickupCode) + 1 : 901;
                PickupCodeTextBox.Text = nextCode.ToString();
            }
        }

        private void LoadComboBoxes()
        {
            using Up02Context context = new Up02Context();

            ProductComboBox.ItemsSource = context.Products.OrderBy(p => p.Name).ToList();
            StatusComboBox.ItemsSource = context.OrderStatuses.OrderBy(s => s.Id).ToList();

            var points = context.PickupPoints
                .Include(pp => pp.City)
                .Include(pp => pp.Street)
                .Include(pp => pp.Building)
                .ToList()
                .Select(pp => new
                {
                    pp.Id,
                    DisplayAddress = $"{pp.PostalCode}, г. {pp.City.Name}, ул. {pp.Street.Name}" +
                                     (pp.Building != null ? $", д. {pp.Building.Number}" : string.Empty)
                })
                .ToList();
            PickupPointComboBox.ItemsSource = points;

            var clients = context.Users
                .OrderBy(u => u.LastName)
                .ToList()
                .Select(u => new
                {
                    u.Id,
                    DisplayName = $"{u.LastName} {u.FirstName} {u.Patronymic}".Trim()
                })
                .ToList();
            UserComboBox.ItemsSource = clients;

            if (StatusComboBox.Items.Count > 0)
            {
                StatusComboBox.SelectedIndex = 0;
            }
        }

        private void LoadOrderData(int id)
        {
            using Up02Context context = new Up02Context();
            Order? order = context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
            {
                MessageBox.Show("Заказ не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
                return;
            }

            IdTextBox.Text = order.Id.ToString();
            StatusComboBox.SelectedValue = order.StatusId;
            PickupPointComboBox.SelectedValue = order.PickupPointId;
            UserComboBox.SelectedValue = order.UsersId;
            OrderDatePicker.SelectedDate = order.OrderDate.ToDateTime(TimeOnly.MinValue);
            DeliveryDatePicker.SelectedDate = order.DeliveryDate.ToDateTime(TimeOnly.MinValue);
            PickupCodeTextBox.Text = order.PickupCode.ToString();

            OrderItem? firstItem = order.OrderItems.FirstOrDefault();
            if (firstItem != null)
            {
                ProductComboBox.SelectedValue = firstItem.ProductId;
                AmountTextBox.Text = firstItem.Amount.ToString();
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductComboBox.SelectedValue == null || StatusComboBox.SelectedValue == null ||
                PickupPointComboBox.SelectedValue == null || UserComboBox.SelectedValue == null ||
                OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните все обязательные поля, отмеченные звездочкой (*).",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(AmountTextBox.Text.Trim(), out int amount) || amount <= 0)
            {
                MessageBox.Show("Количество товара в заказе должно быть целым положительным числом.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(PickupCodeTextBox.Text.Trim(), out int pickupCode) || pickupCode <= 0)
            {
                MessageBox.Show("Код получения должен быть целым положительным числом.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (DeliveryDatePicker.SelectedDate.Value < OrderDatePicker.SelectedDate.Value)
            {
                MessageBox.Show("Дата доставки не может быть раньше даты заказа.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                using Up02Context context = new Up02Context();

                Order order;
                if (_orderId.HasValue)
                {
                    order = context.Orders
                        .Include(o => o.OrderItems)
                        .First(o => o.Id == _orderId.Value);
                }
                else
                {
                    order = new Order();
                    int maxOrderId = context.Orders.Any() ? context.Orders.Max(o => o.Id) : 0;
                    order.Id = maxOrderId + 1;
                    context.Orders.Add(order);
                }

                order.StatusId = (int)StatusComboBox.SelectedValue;
                order.PickupPointId = (int)PickupPointComboBox.SelectedValue;
                order.UsersId = (int)UserComboBox.SelectedValue;
                order.OrderDate = DateOnly.FromDateTime(OrderDatePicker.SelectedDate.Value);
                order.DeliveryDate = DateOnly.FromDateTime(DeliveryDatePicker.SelectedDate.Value);
                order.PickupCode = pickupCode;

                int selectedProductId = (int)ProductComboBox.SelectedValue;
                OrderItem? item = order.OrderItems.FirstOrDefault();
                if (item == null)
                {
                    item = new OrderItem();
                    int maxItemId = context.OrderItems.Any() ? context.OrderItems.Max(oi => oi.Id) : 0;
                    item.Id = maxItemId + 1;
                    item.OrderId = order.Id;
                    context.OrderItems.Add(item);
                }

                item.ProductId = selectedProductId;
                item.Amount = amount;

                context.SaveChanges();
                MessageBox.Show("Данные заказа успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заказа:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

