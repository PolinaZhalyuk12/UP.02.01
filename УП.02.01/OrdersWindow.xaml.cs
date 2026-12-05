using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace BikeDrive;

public partial class OrdersWindow : Window
{
    private bool editWindowOpened = false;

    public Visibility DeleteVisibility => App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

    public OrdersWindow()
    {
        InitializeComponent();
        DataContext = this;

        UserNameText.Text = App.UserName;
        AddButton.Visibility = App.IsAdmin ? Visibility.Visible : Visibility.Collapsed;

        LoadOrders();
    }

    private void LoadOrders()
    {
        try
        {
            var db = Core.Context;
            OrdersList.ItemsSource = db.Orders
                .Include(o => o.OrderStatuses)
                .Include(o => o.PickupPoints)
                .Include(o => o.OrderItems.Select(i => i.Products))
                .AsNoTracking()
                .OrderBy(o => o.OrderId)
                .ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось загрузить заказы из базы данных.\n\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenEditWindow(int? orderId)
    {
        if (editWindowOpened) return;

        editWindowOpened = true;
        var editWindow = new OrderEditWindow(orderId);
        editWindow.Owner = this;
        bool? saved = editWindow.ShowDialog();
        editWindowOpened = false;

        if (saved == true)
        {
            LoadOrders();
        }
    }

    private void OrdersList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var order = OrdersList.SelectedItem as Orders;
        if (order == null) return;

        if (App.IsAdmin)
        {
            OrdersList.SelectedItem = null;
            OpenEditWindow(order.OrderId);
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        OpenEditWindow(null);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        int orderId = (int)((Button)sender).Tag;

        if (!(MessageBox.Show("Удалить заказ №" + orderId + " вместе с его составом? Это действие нельзя отменить.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes))
        {
            return;
        }

        try
        {
            var db = Core.Context;
            var order = db.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.OrderId == orderId);
            if (order != null)
            {
                db.OrderItems.RemoveRange(order.OrderItems);
                db.Orders.Remove(order);
                db.SaveChanges();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось удалить заказ.\n\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        LoadOrders();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}