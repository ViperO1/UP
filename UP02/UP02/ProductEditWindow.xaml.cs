using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using Microsoft.Win32;
using UP02.Models;
using Path = System.IO.Path;

namespace UP02
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        private string? _selectedSourceImagePath = null;
        private string? _currentImageFileName = null;

        public ProductEditWindow(int? productId)
        {
            InitializeComponent();
            _productId = productId;
            LoadComboBoxes();

            if (_productId.HasValue)
            {
                this.Title = "Редактирование товара";
                IdPanel.Visibility = Visibility.Visible;
                LoadProductData(_productId.Value);
            }
            else
            {
                this.Title = "Добавление товара";
                SetDefaultImage();
            }
        }

        private void LoadComboBoxes()
        {
            using Up02Context context = new Up02Context();
            CategoryComboBox.ItemsSource = context.Categories.OrderBy(c => c.Name).ToList();
            PublisherComboBox.ItemsSource = context.Publishers.OrderBy(p => p.Name).ToList();
            SupplierComboBox.ItemsSource = context.Suppliers.OrderBy(s => s.Name).ToList();
            UnitComboBox.ItemsSource = context.Units.OrderBy(u => u.Name).ToList();

            if (UnitComboBox.Items.Count > 0)
            {
                UnitComboBox.SelectedIndex = 0;
            }
        }

        private void LoadProductData(int id)
        {
            using Up02Context context = new Up02Context();
            Product? product = context.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
            {
                MessageBox.Show("Товар не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
                return;
            }

            IdTextBox.Text = product.Id.ToString();
            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.Name;
            CategoryComboBox.SelectedValue = product.CategoryId;
            PublisherComboBox.SelectedValue = product.PublisherId;
            SupplierComboBox.SelectedValue = product.SupplierId;
            UnitComboBox.SelectedValue = product.UnitId;
            PriceTextBox.Text = product.Price.ToString("0.00", CultureInfo.InvariantCulture);
            StockTextBox.Text = product.StockQuantity.ToString();
            DiscountTextBox.Text = product.Discount.ToString();
            DescriptionTextBox.Text = product.Description ?? string.Empty;

            _currentImageFileName = product.Image;
            if (!string.IsNullOrWhiteSpace(_currentImageFileName))
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", _currentImageFileName);
                if (File.Exists(fullPath))
                {
                    LoadImageFromFile(fullPath);
                    return;
                }
            }

            SetDefaultImage();
        }

        private void SetDefaultImage()
        {
            Uri fallbackUri = new Uri("pack://application:,,,/Resource/picture.png");
            ProductPreviewImage.Source = new BitmapImage(fallbackUri);
        }

        private void LoadImageFromFile(string path)
        {
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            ProductPreviewImage.Source = bitmap;
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
            if (dialog.ShowDialog() == true)
            {
                _selectedSourceImagePath = dialog.FileName;
                LoadImageFromFile(_selectedSourceImagePath);
            }
        }

        private string SaveResizedImage(string sourcePath)
        {
            string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            if (!Directory.Exists(imagesFolder))
            {
                Directory.CreateDirectory(imagesFolder);
            }

            string newFileName = $"{Guid.NewGuid()}.jpg";
            string destinationPath = Path.Combine(imagesFolder, newFileName);

            using Bitmap originalBitmap = new Bitmap(sourcePath);
            using Bitmap resizedBitmap = new Bitmap(300, 200);
            using Graphics graphics = Graphics.FromImage(resizedBitmap);
            graphics.DrawImage(originalBitmap, 0, 0, 300, 200);
            resizedBitmap.Save(destinationPath, ImageFormat.Jpeg);

            return newFileName;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(article) || string.IsNullOrEmpty(name) ||
                CategoryComboBox.SelectedValue == null || PublisherComboBox.SelectedValue == null ||
                SupplierComboBox.SelectedValue == null || UnitComboBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните все обязательные поля, отмеченные звездочкой (*).",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string priceNormalized = PriceTextBox.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceNormalized, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть неотрицательным числом (допускаются сотые части).",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(StockTextBox.Text.Trim(), out int stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе должно быть целым неотрицательным числом.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(DiscountTextBox.Text.Trim(), out int discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть целым числом от 0 до 100.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                using Up02Context context = new Up02Context();

                bool articleExists = context.Products.Any(p => p.Article == article && p.Id != (_productId ?? 0));
                if (articleExists)
                {
                    MessageBox.Show("Товар с таким артикулом уже существует в базе данных.",
                        "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                Product product;
                if (_productId.HasValue)
                {
                    product = context.Products.First(p => p.Id == _productId.Value);
                }
                else
                {
                    product = new Product();
                    int maxId = context.Products.Any() ? context.Products.Max(p => p.Id) : 0;
                    product.Id = maxId + 1;
                    context.Products.Add(product);
                }

                product.Article = article;
                product.Name = name;
                product.CategoryId = (int)CategoryComboBox.SelectedValue;
                product.PublisherId = (int)PublisherComboBox.SelectedValue;
                product.SupplierId = (int)SupplierComboBox.SelectedValue;
                product.UnitId = (int)UnitComboBox.SelectedValue;
                product.Price = Math.Round(price, 2);
                product.StockQuantity = stock;
                product.Discount = discount;
                product.Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim();

                if (!string.IsNullOrEmpty(_selectedSourceImagePath))
                {
                    string savedFileName = SaveResizedImage(_selectedSourceImagePath);

                    if (!string.IsNullOrWhiteSpace(_currentImageFileName))
                    {
                        string oldImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", _currentImageFileName);
                        if (File.Exists(oldImagePath))
                        {
                            File.Delete(oldImagePath);
                        }
                    }

                    product.Image = savedFileName;
                }

                context.SaveChanges();
                MessageBox.Show("Данные товара успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении товара:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

