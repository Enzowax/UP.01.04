using System.Configuration;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Data.Entity;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media.Imaging;
using ShoeStore.Data;

namespace ShoeStore;

internal sealed class Account
{
    public const string GuestRole = "Гость";
    public const string CustomerRole = "Клиент";
    public const string ManagerRole = "Менеджер";
    public const string AdministratorRole = "Администратор";

    public static Account Guest { get; } = new Account(GuestRole, GuestRole);

    public Account(string fullName, string role)
    {
        FullName = fullName;
        Role = role;
    }

    public string FullName { get; }
    public string Role { get; }
    public bool IsAdmin => Role == AdministratorRole;
    public bool CanViewOrders => Role == ManagerRole || Role == AdministratorRole;
}

internal sealed class Store
{
    private static readonly BitmapImage Placeholder = new(new Uri("pack://application:,,,/Assets/picture.png"));

    public async Task<Account?> SignInAsync(string login, string password)
    {
        using var model = new ShoeStoreEntities();
        var account = await model.user
            .Where(user => user.login == login)
            .Select(user => new { Name = user.full_name, Hash = user.password_hash, Role = user.user_role.name })
            .FirstOrDefaultAsync();

        if (account is null)
            return null;

        var signedIn = new Account(account.Name, account.Role);
        if (!signedIn.CanViewOrders && signedIn.Role != Account.CustomerRole)
            return null;

        bool passwordMatches = await Task.Run(() => VerifyPassword(password, account.Hash));
        return passwordMatches ? signedIn : null;
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2_sha256" ||
            !int.TryParse(parts[1], out int iterations) || iterations is < 1 or > 2_000_000)
            return false;

        try
        {
            if (parts[2].Length != 32 || parts[3].Length != 64)
                return false;

            byte[] salt = DecodeHex(parts[2]);
            byte[] expected = DecodeHex(parts[3]);
            using var derivation = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
            byte[] actual = derivation.GetBytes(expected.Length);
            int difference = 0;
            for (int i = 0; i < expected.Length; i++)
                difference |= actual[i] ^ expected[i];
            return difference == 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] DecodeHex(string hex)
    {
        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    public async Task<List<product>> GetProductsAsync()
    {
        using var model = new ShoeStoreEntities();
        model.ContextOptions.LazyLoadingEnabled = false;
        var products = await model.product
            .Include(nameof(product.category))
            .Include(nameof(product.manufacturer))
            .Include(nameof(product.supplier))
            .Include(nameof(product.unit))
            .Include(nameof(product.product_stock))
            .ToListAsync();

        foreach (product item in products)
            item.Photo = LoadPhoto(item.photo_path);

        return products;
    }

    public async Task<List<customer_order>> GetOrdersAsync(Account account)
    {
        if (!account.CanViewOrders)
            throw new InvalidOperationException("У текущей роли нет доступа к заказам.");

        using var model = new ShoeStoreEntities();
        model.ContextOptions.LazyLoadingEnabled = false;
        return await model.customer_order
            .Include(nameof(customer_order.order_item))
            .Include(nameof(customer_order.pickup_point))
            .Include(nameof(customer_order.order_status))
            .OrderBy(order => order.order_id)
            .ToListAsync();
    }

    internal static BitmapImage LoadPhoto(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return Placeholder;

        string fileName = Path.GetFileName(relativePath);
        string file = Path.Combine(AppContext.BaseDirectory, "images", fileName);
        if (!File.Exists(file))
            return Placeholder;

        try
        {
            using var stream = File.OpenRead(file);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 300;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException or ArgumentException)
        {
            return Placeholder;
        }
    }

    internal static bool IsDataError(Exception ex) =>
        ex is System.Data.Entity.Core.UpdateException or EntityException or SqlException or ConfigurationErrorsException or IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException;
}
