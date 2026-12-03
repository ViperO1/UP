using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using UP02.Helpers;
using UP02.Models;

namespace UP02
{
    public partial class ProductsWindow : Window
    {
        private List<ProductCardModel> _allProducts = new List<ProductCardModel>();

        public ProductsWindow()
        {
            InitializeComponent();
            ConfigureInterfaceByRole();
            LoadProducts();
        }

        private void ConfigureInterfaceByRole()
        {
            UserFullNameTextBlock.Text = AppSession.GetUserFullName();

            User? currentUser = AppSession.CurrentUser;
            if (currentUser == null)
            {
                return;
            }

            if (currentUser.Role == 1 || currentUser.Role == 2)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
            }

            if (currentUser.Role == 1)
            {
                AddProductButton.Visibility = Visibility.Visible;
                DeleteProductButton.Visibility = Visibility.Visible;
            }
        }

        public void LoadProducts()
        {
            try
            {
                using Up02Context context = new Up02Context();
                List<Product> products = context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Publisher)
                    .Include(p => p.Supplier)
                    .Include(p => p.Unit)
                    .OrderBy(p => p.Id)
                    .ToList();

                _allProducts = products
                    .Select(p => new ProductCardModel(p))
                    .ToList();

                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить список товаров:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterControls_Changed(object sender, EventArgs e)
        {
            if (IsLoaded)
            {
                ApplyFiltersAndSort();
            }
        }

        private void ApplyFiltersAndSort()
        {
            IEnumerable<ProductCardModel> filtered = _allProducts;

            string searchText = SearchTextBox?.Text.Trim().ToLower() ?? string.Empty;
            if (!string.IsNullOrEmpty(searchText))
            {
                string[] terms = searchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                filtered = filtered.Where(p =>
                {
                    string allText = $"{p.Article} {p.Name} {p.CategoryName} {p.Description} {p.PublisherName} {p.SupplierName} {p.UnitName}".ToLower();
                    return terms.All(term => allText.Contains(term));
                });
            }

            int discountIndex = DiscountFilterComboBox?.SelectedIndex ?? 0;
            if (discountIndex == 1)
            {
                filtered = filtered.Where(p => p.Discount >= 0 && p.Discount <= 12);
            }
            else if (discountIndex == 2)
            {
                filtered = filtered.Where(p => p.Discount >= 13 && p.Discount <= 16);
            }
            else if (discountIndex == 3)
            {
                filtered = filtered.Where(p => p.Discount >= 17);
            }

            int sortIndex = SortComboBox?.SelectedIndex ?? 0;
            if (sortIndex == 1)
            {
                filtered = filtered.OrderBy(p => p.FinalPrice);
            }
            else if (sortIndex == 2)
            {
                filtered = filtered.OrderByDescending(p => p.FinalPrice);
            }
            else if (sortIndex == 3)
            {
                filtered = filtered.OrderBy(p => p.StockQuantity);
            }
            else if (sortIndex == 4)
            {
                filtered = filtered.OrderByDescending(p => p.StockQuantity);
            }

            ProductsListBox.ItemsSource = filtered.ToList();
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListBox.SelectedItem is not ProductCardModel selectedCard)
            {
                MessageBox.Show("Выберите товар из списка для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар «{selectedCard.Name}»?",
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

                bool isInOrder = context.OrderItems.Any(oi => oi.ProductId == selectedCard.Id);
                if (isInOrder)
                {
                    MessageBox.Show("Невозможно удалить выбранный товар, так как он присутствует в одном или нескольких заказах.",
                        "Запрещенное действие", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Product? productToDelete = context.Products.FirstOrDefault(p => p.Id == selectedCard.Id);
                if (productToDelete != null)
                {
                    string? imageName = productToDelete.Image;

                    context.Products.Remove(productToDelete);
                    context.SaveChanges();

                    if (!string.IsNullOrWhiteSpace(imageName))
                    {
                        string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", imageName);
                        if (File.Exists(imagePath))
                        {
                            File.Delete(imagePath);
                        }
                    }

                    MessageBox.Show("Товар успешно удален.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadProducts();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении товара:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
        private ProductEditWindow? _activeEditWindow = null;

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenEditWindow(null);
        }

        private void ProductsListBox_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (AppSession.CurrentUser?.Role != 1)
            {
                return;
            }

            if (ProductsListBox.SelectedItem is ProductCardModel selectedCard)
            {
                OpenEditWindow(selectedCard.Id);
            }
        }

        private void OpenEditWindow(int? productId)
        {
            if (_activeEditWindow != null)
            {
                MessageBox.Show("Окно добавления или редактирования товара уже открыто." );
                _activeEditWindow.Activate();
                return;
            }

            _activeEditWindow = new ProductEditWindow(productId);
            _activeEditWindow.Closed += (s, args) =>
            {
                _activeEditWindow = null;
                LoadProducts();
            };
            _activeEditWindow.Show();
        }
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            _activeEditWindow?.Close();
            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.Show();
            this.Close();
        }
    }

}
