using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BikeDrive;

public partial class Products
{
    // ---- поля только для отображения в списке товаров ----

    public string Title => this.Categories?.CategoryName + " | " + this.ProductName;

    public string DescriptionText => "Описание товара: " + this.Description;

    public string ManufacturerText => "Производитель: " + this.Manufacturers?.ManufacturerName;

    public string SupplierText => "Поставщик: " + this.Suppliers?.SupplierName;

    public string UnitText => "Единица измерения: " + this.Units?.UnitName;

    public string StockText => "Количество на складе: " + this.Stock;

    public decimal FinalPrice => Math.Round(this.Price * (100 - this.Discount) / 100, 2);

    public string OldPriceText => this.Price.ToString("N2") + " руб.";

    public string FinalPriceText => FinalPrice.ToString("N2") + " руб.";

    // старая цена показывается (и зачёркивается) только если есть скидка
    public Visibility OldPriceVisibility => this.Discount > 0 ? Visibility.Visible : Visibility.Collapsed;

    public string DiscountText => this.Discount.ToString("0.##") + "%";

    public Visibility DeleteVisibility => App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

    public BitmapImage PhotoImage => LoadImage(this.Photo);

    // нет на складе - серый, скидка больше 15% - #483D8B, иначе белый
    public Brush RowBackground
    {
        get
        {
            if (this.Stock <= 0)
            {
                return Brushes.LightGray;
            }
            if (this.Discount > 15)
            {
                return (Brush)new BrushConverter().ConvertFrom("#483D8B");
            }
            return Brushes.White;
        }
    }

    // ---- работа с фото товара ----

    public const string PlaceholderPath = "Images/picture.png";
    public const string ProductsFolder = "Images/products";

    private const double MaxPhotoWidth = 300;
    private const double MaxPhotoHeight = 200;

    public static string GetFullPath(string relativePath)
    {
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
    }

    public static BitmapImage LoadImage(string relativePath)
    {
        string fullPath = GetFullPath(PlaceholderPath);
        if (!string.IsNullOrWhiteSpace(relativePath) && File.Exists(GetFullPath(relativePath)))
        {
            fullPath = GetFullPath(relativePath);
        }

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(fullPath);
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static string SavePhoto(string sourceFile)
    {
        var source = new BitmapImage();
        source.BeginInit();
        source.CacheOption = BitmapCacheOption.OnLoad;
        source.UriSource = new Uri(sourceFile);
        source.EndInit();

        double scale = Math.Min(MaxPhotoWidth / source.PixelWidth, MaxPhotoHeight / source.PixelHeight);
        BitmapSource result = source;
        if (scale < 1)
        {
            result = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        }

        string folder = GetFullPath(ProductsFolder);
        Directory.CreateDirectory(folder);

        string fileName = Guid.NewGuid().ToString("N") + ".jpg";
        var encoder = new JpegBitmapEncoder();
        encoder.QualityLevel = 90;
        encoder.Frames.Add(BitmapFrame.Create(result));
        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            encoder.Save(stream);
        }

        return ProductsFolder + "/" + fileName;
    }

    public static void DeletePhoto(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        try
        {
            string fullPath = GetFullPath(relativePath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException)
        {
            // файл занят - не страшно, фото в базе уже заменено
        }
    }
}