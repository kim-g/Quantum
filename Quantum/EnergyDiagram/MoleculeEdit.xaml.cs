using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для MoleculeEdit.xaml
    /// </summary>
    public partial class MoleculeEdit : Window
    {
        private double homoEnergy;
        private double lumoEnergy;

        public MoleculeEdit()
        {
            InitializeComponent();
        }

        private void HOMO_Img_MouseUp(object sender, RoutedEventArgs e)
        {
            PasteImage(HOMO_Img, HOMO_Placeholder, "HOMO");
        }

        private void LUMO_Img_MouseUp(object sender, RoutedEventArgs e)
        {
            PasteImage(LUMO_Img, LUMO_Placeholder, "LUMO");
        }

        /// <summary>
        /// Вставляет изображение из буфера обмена. При отсутствии изображения
        /// текущее изображение (или пустая заглушка) не изменяются.
        /// </summary>
        private void PasteImage(Image target, TextBlock placeholder, string levelName)
        {
            if (ClipboardImageHelper.TryGetImage(out BitmapSource image, out string error))
            {
                target.Source = image;
                if (placeholder != null)
                    placeholder.Visibility = Visibility.Collapsed;
                SetStatus($"Изображение {levelName} вставлено из буфера обмена.", false);
            }
            else
            {
                SetStatus(error ?? "В буфере обмена нет изображения.", true);
            }
        }

        private void SetStatus(string text, bool isError)
        {
            StatusLabel.Text = text ?? "";
            StatusLabel.Foreground = isError
                ? new SolidColorBrush(Color.FromRgb(0x99, 0x1B, 0x1B))
                : new SolidColorBrush(Color.FromRgb(0x16, 0x65, 0x34));
        }

        /// <summary>
        /// Добавление нового элемента
        /// </summary>
        public static EnergyElement Add()
        {
            MoleculeEdit ME = new MoleculeEdit();
            ME.Title = "Добавить молекулу";
            ME.TitleText.Text = "Новая молекула";
            ME.SaveBtn.Content = "Добавить";
            if (ME.ShowDialog() == true)
                return ME.BuildElement(null);
            return null;
        }

        /// <summary>
        /// Редактирование существующего элемента. Возвращает null при отмене.
        /// </summary>
        public static EnergyElement Edit(EnergyElement EE)
        {
            if (EE == null) return null;
            MoleculeEdit ME = new MoleculeEdit();
            ME.Title = "Редактировать молекулу";
            ME.TitleText.Text = "Редактирование молекулы";
            ME.SaveBtn.Content = "Сохранить";
            ME.MolNameTB.Text = EE.Name ?? "";
            ME.HOMO_Value.Text = EE.HOMO.Energy.ToString("0.####", CultureInfo.CurrentCulture);
            ME.LUMO_Value.Text = EE.LUMO.Energy.ToString("0.####", CultureInfo.CurrentCulture);
            ME.HOMO_Img.Source = EE.HOMO.Picture;
            ME.LUMO_Img.Source = EE.LUMO.Picture;
            ME.HOMO_Placeholder.Visibility = HasPicture(EE.HOMO.Picture) ? Visibility.Collapsed : Visibility.Visible;
            ME.LUMO_Placeholder.Visibility = HasPicture(EE.LUMO.Picture) ? Visibility.Collapsed : Visibility.Visible;

            if (ME.ShowDialog() == true)
                return ME.BuildElement(EE);
            return null;
        }

        private static bool HasPicture(ImageSource source)
        {
            BitmapSource bitmap = source as BitmapSource;
            return bitmap != null && bitmap.PixelWidth > 0 && bitmap.PixelHeight > 0;
        }

        private EnergyElement BuildElement(EnergyElement target)
        {
            EnergyElement EE = target ?? new EnergyElement();
            EE.Name = MolNameTB.Text.Trim();
            EE.HOMO.Picture = HOMO_Img.Source;
            EE.LUMO.Picture = LUMO_Img.Source;
            EE.HOMO.Energy = homoEnergy;
            EE.LUMO.Energy = lumoEnergy;
            return EE;
        }

        private static bool TryParseEnergy(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string trimmed = text.Trim();
            string normalized = trimmed.Replace(',', '.');
            if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(MolNameTB.Text))
            {
                SetStatus("Введите шифр молекулы.", true);
                MolNameTB.Focus();
                return;
            }
            if (!HasPicture(HOMO_Img.Source) || !HasPicture(LUMO_Img.Source))
            {
                SetStatus("Вставьте изображения HOMO и LUMO из буфера обмена.", true);
                return;
            }
            if (!TryParseEnergy(HOMO_Value.Text, out homoEnergy))
            {
                SetStatus("Введите корректное значение энергии HOMO.", true);
                HOMO_Value.Focus();
                HOMO_Value.SelectAll();
                return;
            }
            if (!TryParseEnergy(LUMO_Value.Text, out lumoEnergy))
            {
                SetStatus("Введите корректное значение энергии LUMO.", true);
                LUMO_Value.Focus();
                LUMO_Value.SelectAll();
                return;
            }

            DialogResult = true;
            Close();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
