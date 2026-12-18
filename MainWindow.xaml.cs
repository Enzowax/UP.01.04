using System.Windows;
using System.Windows.Navigation;

namespace ShoeStore;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ShowLogin();
    }

    private void ShowLogin()
    {
        Title = "Обувь — Вход";
        Screen.Navigate(new LoginPage(ShowCatalog));
    }

    private void ShowCatalog(Account account)
    {
        Title = "Обувь — Каталог товаров";
        Screen.Navigate(new CatalogPage(account, ShowLogin));
    }

    private void Screen_LoadCompleted(object sender, NavigationEventArgs e)
    {
        while (Screen.CanGoBack)
            Screen.RemoveBackEntry();
    }
}
