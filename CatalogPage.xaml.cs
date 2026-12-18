using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using ShoeStore.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShoeStore;

public partial class CatalogPage : Page
{
    private List<product> products = new();
    private readonly Store store = new();
    private readonly Account account;
    private readonly Action openLogin;

    internal CatalogPage(Account account, Action openLogin)
    {
        InitializeComponent();
        this.account = account;
        this.openLogin = openLogin;
        AccountName.Text = account.FullName;
        AccountRole.Text = account.Role;
        AccountRole.Visibility = account.Role == Account.GuestRole ? Visibility.Collapsed : Visibility.Visible;
        OrdersButton.Visibility = account.CanViewOrders ? Visibility.Visible : Visibility.Collapsed;
        Loaded += LoadCatalogOnOpen;
    }

    private async void LoadCatalogOnOpen(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadCatalogOnOpen;
        await LoadPageAsync(false);
    }

    private async void Catalog_Click(object sender, RoutedEventArgs e) => await LoadPageAsync(false);
    private async void Orders_Click(object sender, RoutedEventArgs e) => await LoadPageAsync(true);
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await LoadPageAsync(OrderList.IsVisible);
    private void Logout_Click(object sender, RoutedEventArgs e) => openLogin();

    private async Task LoadPageAsync(bool orders)
    {
        if (orders && !account.CanViewOrders)
            return;

        SetPage(orders);
        CatalogPanel.IsEnabled = false;
        LogoutButton.IsEnabled = false;
        CatalogMessage.Text = orders ? "Загрузка заказов…" : "Загрузка товаров…";

        try
        {
            if (orders)
            {
                var items = await store.GetOrdersAsync(account);
                OrderList.ItemsSource = items;
                CatalogMessage.Text = $"Заказов: {items.Count}";
            }
            else
            {
                products = await store.GetProductsAsync();
                if (account.CanViewOrders)
                {
                    string? selected = SupplierFilter.SelectedItem as string;
                    using var db = new ShoeStoreEntities();
                    var names = db.supplier.OrderBy(s => s.name).Select(s => s.name).ToList();
                    names.Insert(0, "Все поставщики");
                    SupplierFilter.ItemsSource = names;
                    SupplierFilter.SelectedIndex = Math.Max(0, names.IndexOf(selected ?? ""));
                }
                ApplyFilters();
            }
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        {
            CatalogMessage.Text = "Не удалось загрузить данные. Проверьте подключение и нажмите «Обновить».";
            MessageBox.Show(CatalogMessage.Text, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            CatalogPanel.IsEnabled = true;
            LogoutButton.IsEnabled = true;
        }
    }

    private void FiltersChanged(object sender, RoutedEventArgs e)
    {
        if (IsLoaded && CatalogPanel.IsEnabled)
            ApplyFilters();
    }

    private void ApplyFilters()
    {
        IEnumerable<product> result = products;
        if (account.CanViewOrders)
        {
            if (SupplierFilter.SelectedIndex > 0)
                result = result.Where(p => p.supplier.name == (string)SupplierFilter.SelectedItem);

            // Каждое слово может находиться в своём поле товара.
            var words = Search.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            result = result.Where(p =>
            {
                string text = string.Join(" ", p.sku, p.name, p.description, p.category.name,
                    p.manufacturer.name, p.supplier.name, p.unit.name, p.photo_path);
                return words.All(word => text.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0);
            });
            if (Sort.SelectedIndex == 1) result = result.OrderBy(p => p.Quantity);
            if (Sort.SelectedIndex == 2) result = result.OrderByDescending(p => p.Quantity);
        }
        var items = result.ToList();
        ProductList.ItemsSource = items;
        CatalogMessage.Text = items.Count == 0 ? "Товары не найдены." : $"Товаров: {items.Count}";
    }

    private void Add_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

    private void Edit_Click(object sender, MouseButtonEventArgs e) =>
        OpenEditor(((FrameworkElement)sender).DataContext);

    private async void OpenEditor(object? item)
    {
        if (!account.IsAdmin || !CatalogPanel.IsEnabled) return;
        bool orders = OrderList.IsVisible;
        try
        {
            Window editor = orders
                ? new OrderWindow(account, (item as customer_order)?.order_id)
                : new ProductWindow(account, (item as product)?.sku);
            editor.Owner = Window.GetWindow(this);
            if (editor.ShowDialog() == true)
                await LoadPageAsync(orders);
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        {
            MessageBox.Show("Не удалось открыть запись. Обновите список и проверьте соединение с базой.",
                "Ошибка открытия", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SetPage(bool orders)
    {
        Filters.Visibility = !orders && account.CanViewOrders ? Visibility.Visible : Visibility.Collapsed;
        OrdersButton.Visibility = !orders && account.CanViewOrders ? Visibility.Visible : Visibility.Collapsed;
        AddButton.Visibility = account.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        AddButton.Content = orders ? "Добавить заказ" : "Добавить товар";
        Title = PageHeading.Text = orders ? "Заказы" : "Каталог товаров";
        if (Window.GetWindow(this) is Window window)
            window.Title = $"Обувь — {PageHeading.Text}";
        ProductList.Visibility = orders ? Visibility.Collapsed : Visibility.Visible;
        OrderList.Visibility = orders ? Visibility.Visible : Visibility.Collapsed;
        CatalogButton.Visibility = orders ? Visibility.Visible : Visibility.Collapsed;
    }

}
