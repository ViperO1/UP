using System;
using System.Collections.Generic;
using System.Text;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UP02.Models
{
    public class ProductCardModel
    {
        public Product SourceProduct { get; }

        public ProductCardModel(Product product)
        {
            SourceProduct = product;
        }

        public int Id => SourceProduct.Id;
        public string Article => SourceProduct.Article;
        public string Name => SourceProduct.Name;
        public string CategoryName => SourceProduct.Category?.Name ?? "Без категории";
        public string Description => string.IsNullOrWhiteSpace(SourceProduct.Description)
            ? "Описание отсутствует"
            : SourceProduct.Description;
        public string PublisherName => SourceProduct.Publisher?.Name ?? "Не указан";
        public string SupplierName => SourceProduct.Supplier?.Name ?? "Не указан";
        public decimal Price => SourceProduct.Price;
        public string UnitName => SourceProduct.Unit?.Name ?? "шт.";
        public int StockQuantity => SourceProduct.StockQuantity;
        public int Discount => SourceProduct.Discount;

        public Visibility OriginalPriceVisibility
        {
            get
            {
                return Discount > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                decimal multiplier = 1m - (Discount / 100m);
                decimal finalPrice = Math.Round(Price * multiplier, 2);
                return finalPrice;
            }
        }

        public Brush CardBackground
        {
            get
            {
                if (StockQuantity == 0)
                {
                    return Brushes.LightGray;
                }

                if (Discount > 25)
                {
                    BrushConverter converter = new BrushConverter();
                    return (Brush)converter.ConvertFromString("#23E1EF")!;
                }

                BrushConverter defaultConverter = new BrushConverter();
                return (Brush)defaultConverter.ConvertFromString("#ABCFCE")!;
            }
        }

        public ImageSource ProductImage
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(SourceProduct.Image))
                {
                    string imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", SourceProduct.Image);
                    if (File.Exists(imagePath))
                    {
                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        return bitmap;
                    }
                }

                Uri fallbackUri = new Uri("pack://application:,,,/Resource/picture.png");
                BitmapImage fallbackBitmap = new BitmapImage(fallbackUri);
                return fallbackBitmap;
            }
        }
    }
}

