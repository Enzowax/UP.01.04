using ShoeStore.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShoeStore;

public partial class OrderWindow : Window
{
    private readonly int? id;
    private readonly List<string> articles;

    internal OrderWindow(Account account, int? id)
    {
        if (!account.IsAdmin) throw new UnauthorizedAccessException();
        InitializeComponent();
        this.id = id;
        using var db = new ShoeStoreEntities();
        articles = db.product.OrderBy(p => p.sku).Select(p => p.sku).ToList();
        Status.ItemsSource = db.order_status.ToList();
        Point.ItemsSource = db.pickup_point.ToList();
        Customer.ItemsSource = db.user.OrderBy(u => u.full_name).ToList();
        if (id == null)
        {
            Title = "Добавление заказа";
            DeleteButton.Visibility = Visibility.Collapsed;
            Ordered.SelectedDate = DateTime.Today;
            AddLine(null, 1);
            return;
        }
        Title = $"Редактирование заказа № {id}";
        var order = db.customer_order.Include("order_item").Single(o => o.order_id == id);
        Status.SelectedValue = order.status_id;
        Point.SelectedValue = order.pickup_point_id;
        Customer.SelectedValue = order.customer_id;
        Ordered.SelectedDate = order.ordered_on;
        Delivery.SelectedDate = order.delivery_on;
        foreach (var item in order.order_item)
            AddLine(item.sku, item.quantity);
    }

    private void AddLine_Click(object sender, RoutedEventArgs e) => AddLine(null, 1);

    private void AddLine(string? sku, int quantity)
    {
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        var remove = new Button { Content = "Убрать", Margin = new Thickness(8, 0, 0, 0) };
        remove.Click += (_, _) => Lines.Children.Remove(row);
        var count = new TextBox { Text = quantity.ToString(), Width = 105, Margin = new Thickness(8, 0, 0, 0) };
        DockPanel.SetDock(remove, Dock.Right);
        DockPanel.SetDock(count, Dock.Right);
        row.Children.Add(remove);
        row.Children.Add(count);
        row.Children.Add(new ComboBox { ItemsSource = articles, SelectedItem = sku });
        Lines.Children.Add(row);
    }

    private void InvalidDate(object sender, DatePickerDateValidationErrorEventArgs e)
    {
        ((DatePicker)sender).SelectedDate = null;
        Error("Укажите существующую дату в формате ДД.ММ.ГГГГ или выберите её в календаре.");
    }

    private Dictionary<string, int>? ReadItems()
    {
        if (Lines.Children.Count == 0)
        { Error("Добавьте хотя бы одну позицию заказа."); return null; }

        var items = new Dictionary<string, int>();
        foreach (DockPanel row in Lines.Children)
        {
            if (((ComboBox)row.Children[2]).SelectedItem is not string sku)
            { Error("Выберите артикул в каждой строке или уберите незаполненную позицию."); return null; }
            if (!int.TryParse(((TextBox)row.Children[1]).Text, out int quantity) || quantity <= 0)
            { Error("Для каждого артикула укажите целое количество больше нуля."); return null; }
            if (items.ContainsKey(sku))
            { Error($"Артикул {sku} повторяется. Укажите общее количество в одной строке."); return null; }
            items.Add(sku, quantity);
        }
        return items;
    }

    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        var items = ReadItems();
        if (items == null) return;
        try
        {
            using var db = new ShoeStoreEntities();
            var skus = items.Keys.ToList();
            var products = db.product.Where(p => skus.Contains(p.sku)).ToList();
            if (products.Count != items.Count)
            { Error("Состав каталога изменился. Откройте заказ заново."); return; }
            var calculator = new WSUniversalLib.Calculation();
            long total = 0;
            decimal cost = 0;
            var rows = new List<string>();
            foreach (var p in products)
            {
                int count = items[p.sku];
                int units = calculator.GetQuantityForOrder(p.category_id,
                    p.supplier_id, count, (float)p.price, (float)p.discount_pct);
                if (units < 0)
                { Error($"Проверьте цену, скидку, категорию, поставщика и количество для {p.sku}."); return; }
                total += units;
                cost += count * p.FinalPrice;
                rows.Add($"{p.sku} × {count} — {units} усл. ед.");
            }
            MessageBox.Show(this, string.Join("\n", rows) +
                $"\n\nОбъём закупки: {total} усл. ед.\nСтоимость товаров со скидкой: {cost:N2} ₽",
                "Расчёт закупки", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error("Не удалось получить товары. Проверьте подключение к базе."); }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (Status.SelectedItem == null || Point.SelectedItem == null || Customer.SelectedItem == null)
        { Error("Выберите статус, адрес пункта выдачи и покупателя."); return; }
        if (Ordered.SelectedDate == null || Delivery.SelectedDate == null || Delivery.SelectedDate < Ordered.SelectedDate)
        { Error("Заполните обе даты. Дата выдачи должна быть не раньше даты заказа."); return; }
        var items = ReadItems();
        if (items == null) return;
        try
        {
            using var db = new ShoeStoreEntities();
            customer_order order;
            if (id == null)
            {
                order = new customer_order { pickup_code = Guid.NewGuid().ToString("N").Substring(0, 6) };
                db.customer_order.AddObject(order);
            }
            else order = db.customer_order.Include("order_item").Single(o => o.order_id == id);

            order.status_id = (int)Status.SelectedValue;
            order.pickup_point_id = (int)Point.SelectedValue;
            order.customer_id = (int)Customer.SelectedValue;
            order.ordered_on = Ordered.SelectedDate;
            order.delivery_on = Delivery.SelectedDate.Value;

            // Артикул входит в составной ключ, поэтому заменённую позицию удаляем и добавляем заново.
            foreach (var line in order.order_item.ToList())
            {
                if (items.TryGetValue(line.sku, out int quantity))
                {
                    line.quantity = quantity;
                    items.Remove(line.sku);
                }
                else db.order_item.DeleteObject(line);
            }
            foreach (var item in items)
                order.order_item.Add(new order_item { sku = item.Key, quantity = item.Value });
            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error("Заказ не сохранён. Проверьте подключение, обновите список и выберите существующие артикулы."); }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(this, $"Удалить заказ № {id} со всеми позициями? Отменить удаление нельзя.",
            "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try
        {
            using var db = new ShoeStoreEntities();
            db.customer_order.DeleteObject(db.customer_order.Single(o => o.order_id == id));
            db.SaveChanges();
            DialogResult = true;
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error("Не удалось удалить заказ. Проверьте соединение и обновите список заказов."); }
    }

    private void Error(string message) => MessageBox.Show(this, message, "Ошибка при работе с заказом",
        MessageBoxButton.OK, MessageBoxImage.Error);
}
