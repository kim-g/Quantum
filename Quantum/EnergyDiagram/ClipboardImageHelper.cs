using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using WinForms = System.Windows.Forms;

namespace Quantum
{
    /// <summary>
    /// Безопасное получение изображения из буфера обмена.
    /// </summary>
    public static class ClipboardImageHelper
    {
        /// <summary>
        /// Пытается получить изображение из буфера обмена, не изменяя целевой элемент при неудаче.
        /// </summary>
        /// <param name="image">Полученное изображение или null.</param>
        /// <param name="error">Текст ошибки для показа пользователю.</param>
        /// <returns>true, если изображение успешно получено.</returns>
        public static bool TryGetImage(out BitmapSource image, out string error)
        {
            image = null;
            error = null;

            try
            {
                // Сначала пробуем нативный механизм WPF.
                if (Clipboard.ContainsImage())
                    image = Clipboard.GetImage();

                // Резервный вариант через GDI-растровое представление.
                if (image == null)
                {
                    WinForms.IDataObject data = WinForms.Clipboard.GetDataObject();
                    if (data != null && data.GetDataPresent(WinForms.DataFormats.Bitmap))
                    {
                        using (var bitmap = data.GetData(WinForms.DataFormats.Bitmap) as System.Drawing.Bitmap)
                        {
                            if (bitmap != null)
                            {
                                IntPtr hBitmap = bitmap.GetHbitmap();
                                try
                                {
                                    image = Imaging.CreateBitmapSourceFromHBitmap(
                                        hBitmap, IntPtr.Zero, Int32Rect.Empty,
                                        BitmapSizeOptions.FromEmptyOptions());
                                }
                                finally
                                {
                                    NativeMethods.DeleteObject(hBitmap);
                                }
                            }
                        }
                    }
                }

                if (image == null || image.PixelWidth == 0 || image.PixelHeight == 0)
                {
                    image = null;
                    error = "В буфере обмена нет изображения.";
                    return false;
                }

                if (image.CanFreeze)
                    image.Freeze();
                return true;
            }
            catch (COMException)
            {
                error = "Буфер обмена занят другим приложением. Повторите попытку.";
                return false;
            }
            catch (Exception ex)
            {
                error = "Не удалось получить изображение из буфера обмена: " + ex.Message;
                return false;
            }
        }
    }
}
