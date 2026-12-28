using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для GetImageForm.xaml
    /// </summary>
    public partial class GetImageForm : Window
    {
        public GetImageForm()
        {
            InitializeComponent();
        }

        public static ImageSource LoadImage()
        {
            GetImageForm GIF = new GetImageForm();
            GIF.ShowDialog();
            return GIF.GotImage.Source;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (ClipboardImageHelper.TryGetImage(out BitmapSource image, out _))
            {
                GotImage.Source = image;
                Title = "Вставка изображения — изображение получено";
            }
            else
            {
                // Не очищаем уже показанное изображение при отсутствии картинки в буфере.
                Title = "Вставка изображения — в буфере нет изображения";
            }
        }
    }
}
