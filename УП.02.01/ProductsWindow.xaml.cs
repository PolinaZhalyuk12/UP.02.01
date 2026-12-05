using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace BikeDrive;

public partial class ProductsWindow : Window
{
    private List<Products> allProducts;
    private bool editWindowOpened = false;

    public ProductsWindow()
    {
        InitializeComponent();

        UserNameText.Text = App.UserName;

        SortBox.ItemsSource = new List<string>
        {
            "Без сортировки", "Количество: по возрастанию", "Количество: по убыванию",
            "Цена: по возрастанию", "Цена: по убыванию", "Скидка: по возрастанию", "Скидка: по убыванию"
        };
        SortBox.SelectedIndex = 0;

        FilterBox.ItemsSource = new List<string>
        {
            "Все диапазоны", "0 - 11,99%", "12 - 18,99%", "19% и более"
        };
        FilterBox.SelectedIndex = 0;

        if (!App.CanSearch) ToolsPanel.Visibility = Visibility.Collapsed;
        OrdersButton.Visibility = App.CanSearch ? Visibility.Visible : Visibility.Collapsed;
        AddButton.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

        LoadProducts();
    }

    private void LoadProducts()
    {
        try
        {
            var db = Core.Context;
            allProducts = db.Products
                .Include(p => p.Categories)
                .Include(p => p.Manufacturers)
                .Include(p => p.Suppliers)
                .Include(p => p.Units)
                .AsNoTracking()
                .OrderBy(p => p.ProductId)
                .ToList();
        }
        catch (Exception ex)
        {
            allProducts = new List<Products>();
            MessageBox.Show("Не удалось загрузить товары из базы данных.\n\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        UpdateList();
    }

    private void UpdateList()
    {
        if (allProducts == null) return;

        IEnumerable<Products> result = allProducts;

        if (App.CanSearch)
        {
            string text = SearchBox.Text.Trim().ToLower();
            if (text != "")
            {
                result = result.Where(p =>
                    p.Article.ToLower().Contains(text) ||
                    p.ProductName.ToLower().Contains(text) ||
                    p.Categories.CategoryName.ToLower().Contains(text) ||
                    (p.Description ?? "").ToLower().Contains(text) ||
                    p.Manufacturers.ManufacturerName.ToLower().Contains(text) ||
                    p.Suppliers.SupplierName.ToLower().Contains(text) ||
                    p.Units.UnitName.ToLower().Contains(text));
            }

            switch (FilterBox.SelectedIndex)
            {
                case 1: result = result.Where(p => p.Discount >= 0 && p.Discount < 12); break;
                case 2: result = result.Where(p => p.Discount >= 12 && p.Discount < 19); break;
                case 3: result = result.Where(p => p.Discount >= 19); break;
            }

            switch (SortBox.SelectedIndex)
            {
                case 1: result = result.OrderBy(p => p.Stock); break;
                case 2: result = result.OrderByDescending(p => p.Stock); break;
                case 3: result = result.OrderBy(p => p.Price); break;
                case 4: result = result.OrderByDescending(p => p.Price); break;
                case 5: result = result.OrderBy(p => p.Discount); break;
                case 6: result = result.OrderByDescending(p => p.Discount); break;
            }
        }

        var list = result.ToList();
        ProductsList.ItemsSource = list;
        CountText.Text = "Показано товаров: " + list.Count + " из " + allProducts.Count;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateList();
    private void Options_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateList();

    private void OpenEditWindow(int? productId)
    {
        if (editWindowOpened)
        {
            MessageBox.Show("Окно редактирования уже открыто. Закройте его, прежде чем открывать новое.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        editWindowOpened = true;
        var editWindow = new ProductEditWindow(productId);
        editWindow.Owner = this;
        bool? saved = editWindow.ShowDialog();
        editWindowOpened = false;

        if (saved == true) LoadProducts();
    }

    private void ProductsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var product = ProductsList.SelectedItem as Products;
        if (product == null) return;

        if (App.IsAdmin)
        {
            ProductsList.SelectedItem = null;
            OpenEditWindow(product.ProductId);
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e) => OpenEditWindow(null);

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        int productId = (int)((Button)sender).Tag;

        try
        {
            var db = Core.Context;
            var product = db.Products.Find(productId);
            if (product == null)
            {
                MessageBox.Show("Товар уже удалён. Список будет обновлён.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                LoadProducts();
                return;
            }

            if (db.OrderItems.Any(i => i.ProductId == productId))
            {
                MessageBox.Show("Товар «" + product.ProductName + "» присутствует в заказах, поэтому его нельзя удалить. Сначала удалите его из заказов.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(MessageBox.Show("Удалить товар «" + product.ProductName + "»? Это действие нельзя отменить.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes))
            {
                return;
            }

            string photo = product.Photo;
            db.Products.Remove(product);
            db.SaveChanges();
            Products.DeletePhoto(photo);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось удалить товар.\n\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        LoadProducts();
    }

    private void OrdersButton_Click(object sender, RoutedEventArgs e)
    {
        var ordersWindow = new OrdersWindow();
        ordersWindow.Owner = this;
        ordersWindow.ShowDialog();
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentUser = null;
        var loginWindow = new LoginWindow();
        loginWindow.Show();
        Close();
    }
}