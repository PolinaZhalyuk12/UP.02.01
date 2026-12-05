using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BikeDrive;

public partial class Orders
{
    public string ArticleText
    {
        get
        {
            var parts = this.OrderItems?.Select(i => i.Products?.Article + ", " + i.Quantity);
            return parts != null ? string.Join(", ", parts) : string.Empty;
        }
    }

    public string StatusText => "Статус заказа: " + this.OrderStatuses?.StatusName;

    public string AddressText => "Адрес пункта выдачи: " + this.PickupPoints?.Address;

    public string OrderDateText => "Дата заказа: " + this.OrderDate.ToString("dd.MM.yyyy");

    public string DeliveryDateText => this.DeliveryDate.ToString("dd.MM.yyyy");
}