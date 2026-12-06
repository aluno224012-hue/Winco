using System.Windows;
using System.Windows.Controls;
using Winco.Core.Colors;
using Winco.Core.Windows;
using Winco.Platform;
 
namespace Winco.App;
 
/// Interação lógica para MainWindow.xaml
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        LoadWindows();
    }
 
    // A janela que está selecionada na lista, ou null se não houver nenhuma.
    // "as WindowInfo" devolve null em vez de dar erro se não for um WindowInfo.
    private WindowInfo? SelectedWindow => WindowsList.SelectedItem as WindowInfo;
 
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadWindows();
    }
 
    private void LoadWindows()
    {
        WindowsList.ItemsSource = Wincoenumerador.GetTopLevelWindows();
    }
 
    // Corre sempre que o utilizador escolhe (ou deixa de ter) uma janela na lista.
    private void WindowsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        WindowInfo? window = SelectedWindow;
 
        StylePanel.IsEnabled = window is not null;
        StatusText.Text = window is null
            ? "Nenhuma janela selecionada."
            : $"Selecionada: {window.ProcessName} — {window.Title}";
    }
 
    private void ApplyToSelected(string description, Func<nint, int?> action)
    {
        if (SelectedWindow is not WindowInfo window)
        {
            StatusText.Text = "Seleciona primeiro uma janela.";
            return;
        }
 
        int? result = action(window.Handle);
        StatusText.Text = result switch
        {
            null => $"{description}: ignorada. A aplicação já gere a opacidade da janela.",
            < 0 => $"{description}: erro 0x{result.Value:X8} em {window.ProcessName}.",
            _ => $"{description}: HRESULT 0x{result.Value:X8} em {window.ProcessName}."
        };
    }
 
    private void Modo_Escuro_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelected("Modo escuro", handle => DwmStyler.SetDarkTitleBar(handle, true));
    }
 
    private void Cantos_Retos_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelected("Cantos retos", handle => DwmStyler.SetCorners(handle, CornerStyle.Square));
    }
 
    private void Borda_Vermelha_Click(object sender, RoutedEventArgs e)
    {
        uint red = ColorConversion.HexToColorRef("#FF0000");
        ApplyToSelected("Borda vermelha", handle => DwmStyler.SetBorderColor(handle, red));
    }
 
    private void Barra_Azul_Click(object sender, RoutedEventArgs e)
    {
        uint blue = ColorConversion.HexToColorRef("#0078D4");
        ApplyToSelected("Barra azul", handle => DwmStyler.SetCaptionColor(handle, blue));
    }
 
    private void Texto_Branco_Click(object sender, RoutedEventArgs e)
    {
        uint white = ColorConversion.HexToColorRef("#FFFFFF");
        ApplyToSelected("Texto branco", handle => DwmStyler.SetCaptionTextColor(handle, white));
    }

    // Só funciona no Windows 11 22H2 (build 22621) ou mais recente.
    private void Mica_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelected("Mica", handle => DwmStyler.SetBackdrop(handle, BackdropStyle.Mica));
    }

    // 70% de 255 = 178,5 → 179.
    private void Opacidade_Click(object sender, RoutedEventArgs e)
    {
        ApplyToSelected("Opacidade 70%", handle => DwmStyler.SetOpacity(handle, 179));
    }

    // Volta tudo ao que o Windows usa por omissão.
    // 0xFFFFFFFF = "cor por omissão" (DWMWA_COLOR_DEFAULT) para as cores do DWM.
    private void Repor_Click(object sender, RoutedEventArgs e)
    {
        const uint DefaultColor = 0xFFFFFFFF;

        ApplyToSelected("Repor", handle =>
        {
            int[] results =
            [
                DwmStyler.SetDarkTitleBar(handle, false),
                DwmStyler.SetCorners(handle, CornerStyle.Default),
                DwmStyler.SetBorderColor(handle, DefaultColor),
                DwmStyler.SetCaptionColor(handle, DefaultColor),
                DwmStyler.SetCaptionTextColor(handle, DefaultColor),
                DwmStyler.SetBackdrop(handle, BackdropStyle.Auto),
                DwmStyler.ResetOpacity(handle)
            ];
            return Array.Find(results, result => result < 0);
        });
    }
}
