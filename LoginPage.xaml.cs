using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShoeStore;

public partial class LoginPage : Page
{
    private readonly Store store = new();
    private readonly Action<Account> openCatalog;

    internal LoginPage(Action<Account> openCatalog)
    {
        InitializeComponent();
        this.openCatalog = openCatalog;
        Loaded += (_, _) => LoginInput.Focus();
    }

    private async void SignIn_Click(object sender, RoutedEventArgs e) => await SignInAsync();
    private void Guest_Click(object sender, RoutedEventArgs e) => openCatalog(Account.Guest);

    private async Task SignInAsync()
    {
        string login = LoginInput.Text.Trim();
        string password = PasswordInput.Password;
        if (login.Length == 0 || password.Length == 0)
        {
            LoginMessage.Text = "Введите логин и пароль.";
            return;
        }

        LoginPanel.IsEnabled = false;
        LoginMessage.Text = "";
        try
        {
            Account? signedIn = await store.SignInAsync(login, password);
            PasswordInput.Clear();
            if (signedIn is null)
            {
                LoginMessage.Text = "Неверный логин или пароль. Проверьте раскладку и регистр букв.";
                return;
            }
            openCatalog(signedIn);
        }
        catch (Exception ex) when (Store.IsDataError(ex))
        {
            LoginMessage.Text = "Не удалось подключиться к базе данных. Проверьте App.config и повторите вход.";
        }
        finally
        {
            LoginPanel.IsEnabled = true;
            if (LoginPanel.IsVisible)
                PasswordInput.Focus();
        }
    }

}
