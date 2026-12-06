namespace Winco.Platform;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;
using System.Runtime.InteropServices;

// Os tipos que o CsWin32 gera (HWND, HRESULT, DWM_...) são "internal": só existem dentro
// do Winco.Platform. Por isso, os métodos públicos usam só tipos normais de C#
// (nint para a janela, int para o HRESULT, enums nossos) e convertem lá dentro.
// É a mesma ideia do Wincoenumerador, que já devolve a janela como nint.

public enum CornerStyle
{
    Default = 0,      // o Windows decide
    Square = 1,       // sem arredondar
    Round = 2,
    RoundSmall = 3,
}

public enum BackdropStyle
{
    Auto = 0,
    None = 1,
    Mica = 2,
    Acrylic = 3,
    MicaAlt = 4,
}

public static class DwmStyler
{
    private static readonly Dictionary<nint, nint> OriginalExtendedStyles = new();

    // Cores no formato COLORREF: 0x00BBGGRR (vermelho = 0x000000FF).
    // 0xFFFFFFFF = cor por omissão; 0xFFFFFFFE = sem borda.

    public static unsafe int SetCorners(nint window, CornerStyle corners)
    {
        var value = (DWM_WINDOW_CORNER_PREFERENCE)corners;
        HRESULT hr = PInvoke.DwmSetWindowAttribute(
            (HWND)window,
            DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE,
            &value,
            (uint)sizeof(DWM_WINDOW_CORNER_PREFERENCE));
        return hr.Value;
    }

    public static int SetBorderColor(nint window, uint color) =>
        SetUInt(window, DWMWINDOWATTRIBUTE.DWMWA_BORDER_COLOR, color);

    public static int SetCaptionColor(nint window, uint color) =>
        SetUInt(window, DWMWINDOWATTRIBUTE.DWMWA_CAPTION_COLOR, color);

    public static int SetCaptionTextColor(nint window, uint color) =>
        SetUInt(window, DWMWINDOWATTRIBUTE.DWMWA_TEXT_COLOR, color);

    // Algumas janelas só redesenham a barra de título quando a moldura muda,
    // por isso, depois de mudar o modo escuro, pede-se ao Windows que a redesenhe
    // (SWP_FRAMECHANGED), sem mexer na posição, no tamanho, na ordem nem no foco.
    public static int SetDarkTitleBar(nint window, bool enabled)
    {
        int hr = SetUInt(window, DWMWINDOWATTRIBUTE.DWMWA_USE_IMMERSIVE_DARK_MODE, enabled ? 1u : 0u);
        if (hr >= 0)
        {
            PInvoke.SetWindowPos((HWND)window, HWND.Null, 0, 0, 0, 0,
                SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED
                | SET_WINDOW_POS_FLAGS.SWP_NOMOVE
                | SET_WINDOW_POS_FLAGS.SWP_NOSIZE
                | SET_WINDOW_POS_FLAGS.SWP_NOZORDER
                | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }

        return hr;
    }

    // Só funciona no Windows 11 22H2 (build 22621) ou mais recente.
    public static unsafe int SetBackdrop(nint window, BackdropStyle backdrop)
    {
        var value = (DWM_SYSTEMBACKDROP_TYPE)backdrop;
        HRESULT hr = PInvoke.DwmSetWindowAttribute(
            (HWND)window,
            DWMWINDOWATTRIBUTE.DWMWA_SYSTEMBACKDROP_TYPE,
            &value,
            (uint)sizeof(DWM_SYSTEMBACKDROP_TYPE));
        return hr.Value;
    }

    // Os quatro métodos de cor/modo escuro fazem exatamente o mesmo com um uint,
    // por isso ficam todos neste método auxiliar (private: não precisa de ser público).
    private static unsafe int SetUInt(nint window, DWMWINDOWATTRIBUTE attribute, uint value)
    {
        HRESULT hr = PInvoke.DwmSetWindowAttribute((HWND)window, attribute, &value, sizeof(uint));
        return hr.Value;
    }

    // null indica que a própria aplicação já usa WS_EX_LAYERED.
    public static int? SetOpacity(nint window, byte alpha)
    {
        var hwnd = (HWND)window;
        nint style = PInvoke.GetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        int error = Marshal.GetLastPInvokeError();
        if (style == 0 && error != 0)
        {
            return ToHResult(error);
        }

        bool changedStyle = !OriginalExtendedStyles.ContainsKey(window);
        if (changedStyle)
        {
            if ((style & (nint)WINDOW_EX_STYLE.WS_EX_LAYERED) != 0)
            {
                return null;
            }

            int hr = SetExtendedStyle(hwnd, style | (nint)WINDOW_EX_STYLE.WS_EX_LAYERED);
            if (hr < 0)
            {
                return hr;
            }
            OriginalExtendedStyles[window] = style;
        }

        if (PInvoke.SetLayeredWindowAttributes(hwnd, new COLORREF(0), alpha, LAYERED_WINDOW_ATTRIBUTES_FLAGS.LWA_ALPHA))
        {
            return 0;
        }

        int opacityError = ToHResult(Marshal.GetLastPInvokeError());
        if (changedStyle)
        {
            ResetOpacity(window);
        }
        return opacityError;
    }

    public static int ResetOpacity(nint window)
    {
        if (!OriginalExtendedStyles.TryGetValue(window, out nint originalStyle))
        {
            return 0;
        }

        int hr = SetExtendedStyle((HWND)window, originalStyle);
        if (hr >= 0)
        {
            OriginalExtendedStyles.Remove(window);
        }
        return hr;
    }

    private static int SetExtendedStyle(HWND hwnd, nint style)
    {
        nint previous = PInvoke.SetWindowLongPtr(hwnd, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, style);
        int error = Marshal.GetLastPInvokeError();
        return previous == 0 && error != 0 ? ToHResult(error) : 0;
    }

    private static int ToHResult(int error) =>
        error <= 0 ? unchecked((int)0x80004005) : unchecked((int)(0x80070000u | ((uint)error & 0xFFFF)));
}
