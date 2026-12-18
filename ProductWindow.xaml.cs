using Microsoft.Win32;
using ShoeStore.Data;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeStore;

public partial class ProductWindow : Window
{
    private readonly string? sku;
    private readonly string? oldPhoto;
    private BitmapSource? newPhoto;

    internal ProductWindow(Account account, string? sku)
    {
        if (!account.IsAdmin) throw new UnauthorizedAccessException();
        InitializeComponent();
        this.sku = sku;
        using var db = new ShoeStoreEntities();
        Category.ItemsSource = db.category.ToList();
        Maker.ItemsSource = db.manufacturer.ToList();
        Supplier.ItemsSource = db.supplier.ToList();
        Unit.ItemsSource = db.unit.ToList();
        if (sku == null)
        {
            Title = "Добавление товара";
            IdBox.Visibility = DeleteButton.Visibility = Visibility.Collapsed;
            Unit.SelectedIndex = 0;
            AddStockRow(null, 0);
        }
        else
        {
            Title = "Редактирование товара";
            var p = db.product.Include("product_stock").Single(x => x.sku == sku);
            IdBox.Text = $"ID {p.product_id}     Артикул {p.sku}";
            ProductName.Text = p.name;
            Description.Text = p.description;
            Category.SelectedValue = p.category_id;
            Maker.SelectedValue = p.manufacturer_id;
            Supplier.SelectedValue = p.supplier_id;
            Unit.SelectedValue = p.unit_id;
            Price.Text = p.price.ToString("0.00");
            Discount.Text = p.discount_pct.ToString("0.##");
            oldPhoto = p.photo_path;
            foreach (var stock in p.product_stock.OrderBy(s => s.shoe_size))
                AddStockRow(stock.shoe_size, stock.quantity);
            if (StockRows.Children.Count == 0) AddStockRow(p.size_from, 0);
        }
        Photo.Source = Store.LoadPhoto(oldPhoto);
    }

    private void AddStockRow(int? size, int quantity)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(new Label { Content = "Размер" });
        row.Children.Add(new TextBox { Text = size?.ToString() ?? "", Width = 75, IsReadOnly = size.HasValue });
        row.Children.Add(new Label { Content = "Остаток" });
        row.Children.Add(new TextBox { Text = quantity.ToString(), Width = 110 });
        StockRows.Children.Add(row);
    }

    private void Photo_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            LoadImage(dialog.FileName);
        }
        catch (Exception ex) when (Store.IsDataError(ex) || ex is NotSupportedException or FileFormatException or System.Runtime.InteropServices.COMException)
        {
            Error("Не удалось прочитать фото. Выберите исправный файл PNG, JPG или BMP.");
        }
    }

    private void LoadImage(string fileName)
    {
        using var stream = File.OpenRead(fileName);
        var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        double scale = Math.Min(300.0 / image.PixelWidth, 200.0 / image.PixelHeight);
        newPhoto = scale < 1 ? new TransformedBitmap(image, new ScaleTransform(scale, scale)) : image;
        Photo.Source = newPhoto;
    }

    private static bool ReadNumber(string text, out decimal value) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value) && value >= 0 && value == Math.Round(value, 2);

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProductName.Text) || string.IsNullOrWhiteSpace(Description.Text))
        { Error("Заполните наименование и описание товара."); return; }
        if (Category.SelectedItem == null || Maker.SelectedItem == null || Supplier.SelectedItem == null || Unit.SelectedItem == null)
        { Error("Выберите категорию, производителя, поставщика и единицу измерения."); return; }
        if (!ReadNumber(Price.Text, out decimal price) || price > 9999999999.99m)
        { Error("Введите цену от 0 до 9 999 999 999,99 с точностью до копеек."); return; }
        if (!ReadNumber(Discount.Text, out decimal discount) || discount > 100)
        { Error("Укажите скидку от 0 до 100 с точностью до сотых."); return; }

        string? path = null;
        try
        {
            using var db = new ShoeStoreEntities();
            product p;
            if (sku == null)
            {
                int id = (db.product.Max(x => (int?)x.product_id) ?? 0) + 1;
                p = new product { product_id = id, sku = $"P{id:D6}" };
                db.product.AddObject(p);
            }
            else p = db.product.Include("product_stock").Single(x => x.sku == sku);

            foreach (StackPanel row in StockRows.Children)
            {
                if (!int.TryParse(((TextBox)row.Children[1]).Text, out int size) || size <= 0)
                { Error("Введите размер обуви целым числом больше нуля."); return; }
                if (!int.TryParse(((TextBox)row.Children[3]).Text, out int quantity) || quantity < 0)
                { Error("Введите целое количество на складе от 0 до 2 147 483 647."); return; }
                var stock = p.product_stock.SingleOrDefault(x => x.shoe_size == size);
                if (stock == null) p.product_stock.Add(new product_stock { sku = p.sku, shoe_size = size, quantity = quantity });
                else stock.quantity = quantity;
                if (sku == null) p.size_from = p.size_to = size;
            }
            p.name = ProductName.Text.Trim();
            p.description = Description.Text.Trim();
            p.category_id = (int)Category.SelectedValue;
            p.supplier_id = (int)Supplier.SelectedValue;
            p.manufacturer_id = (int)Maker.SelectedValue;
            p.unit_id = (int)Unit.SelectedValue;
            p.price = price;
            p.discount_pct = discount;

            if (newPhoto != null)
            {
                if (oldPhoto != null && !Confirm("После сохранения прежнее фото будет удалено. Заменить его?")) return;
                p.photo_path = $"images/{Guid.NewGuid():N}.png";
                Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "images"));
                path = Path.Combine(AppContext.BaseDirectory, p.photo_path);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(newPhoto));
                using var file = File.Create(path);
                encoder.Save(file);
            }
            db.SaveChanges();
        }
        catch (Exception ex) when (Store.IsDataError(ex) || ex is NotSupportedException or System.Runtime.InteropServices.COMException)
        {
            if (path != null) RemoveFile(path);
            Error("Товар не сохранён. Проверьте подключение к базе и права записи в папку images. Обновите список и повторите.");
            return;
        }
        if (path != null) RemoveOldPhoto();
        DialogResult = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var db = new ShoeStoreEntities();
            if (db.order_item.Any(i => i.sku == sku))
            { Error("Удаление запрещено. Товар входит в заказ и должен остаться в каталоге."); return; }
            var p = db.product.Single(x => x.sku == sku);
            if (!Confirm($"Удалить товар «{p.name}» и его остатки? Отменить удаление нельзя.")) return;
            db.product.DeleteObject(p);
            db.SaveChanges();
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error("Не удалось удалить товар. Обновите каталог и проверьте, не появился ли товар в заказе."); return; }
        RemoveOldPhoto();
        DialogResult = true;
    }

    private void RemoveOldPhoto()
    {
        if (string.IsNullOrWhiteSpace(oldPhoto)) return;
        try
        {
            using var db = new ShoeStoreEntities();
            if (!db.product.Any(p => p.photo_path == oldPhoto))
                RemoveFile(Path.Combine(AppContext.BaseDirectory, "images", Path.GetFileName(oldPhoto)));
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error("Изменения записаны. Проверьте наличие прежнего фото в папке images."); }
    }

    private void RemoveFile(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (Store.IsDataError(ex))
        { Error($"Не удалось удалить файл {path}. Закройте его и проверьте права на папку."); }
    }

    private bool Confirm(string message) => MessageBox.Show(this, message, "Подтверждение",
        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    private void Error(string message) => MessageBox.Show(this, message, "Ошибка при работе с товаром",
        MessageBoxButton.OK, MessageBoxImage.Error);
}
