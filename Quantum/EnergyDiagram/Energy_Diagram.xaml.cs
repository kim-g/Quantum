using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WinForms = System.Windows.Forms;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для Energy_Diagram.xaml
    /// </summary>
    public partial class Energy_Diagram : Window
    {
        private string FileName;
        private EnergiesDB DB;
        private delegate void SimpleDelegate();

        public Energy_Diagram()
        {
            InitializeComponent();
            Energies.MoleculeEdited += OnMoleculeEdited;
            Energies.MoleculeVisibilityChanged += OnMoleculeVisibilityChanged;
            Energies.MoleculeDeleteRequested += OnMoleculeDeleteRequested;
            MoleculesList.ItemsSource = Energies.Source;
        }

        public static void ShowModal(Window owner)
        {
            using (WinForms.SaveFileDialog SD = new WinForms.SaveFileDialog())
            {
                SD.Title = "Открыть или создать диаграмму энергий";
                SD.DefaultExt = ".edb";
                SD.Filter = "Диаграмма энергий (*.edb)|*.edb|Все файлы (*.*)|*.*";
                SD.CheckFileExists = false;
                SD.OverwritePrompt = false;

                string energyDir = MainMenu.Config?.GetConfigValue("energy_dir");
                if (!string.IsNullOrWhiteSpace(energyDir) && Directory.Exists(energyDir))
                    SD.InitialDirectory = energyDir;

                if (SD.ShowDialog() == WinForms.DialogResult.OK)
                {
                    Energy_Diagram form = new Energy_Diagram
                    {
                        Owner = owner,
                        FileName = SD.FileName
                    };
                    form.LoadDiagram();
                    form.ShowDialog();
                }
            }
        }

        private void OnMoleculeEdited(EnergyElement element)
        {
            Save();
            MoleculesList.Items.Refresh();
        }

        private void OnMoleculeVisibilityChanged(EnergyElement element)
        {
            Save();
            MoleculesList.Items.Refresh();
        }

        private void OnMoleculeDeleteRequested(EnergyElement element)
        {
            DeleteMolecules(new List<EnergyElement> { element });
        }

        private void AddBtn_Click(object sender, RoutedEventArgs e)
        {
            EnergyElement newElement = MoleculeEdit.Add();
            if (newElement == null) return;
            Energies.Source.Add(newElement);
            Save();
            MoleculesList.Items.Refresh();
        }

        private void CopyBtn_Click(object sender, RoutedEventArgs e)
        {
            Energies.CopyBitmapImageToClipboard();
        }

        private void ExportSvgBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!Energies.Source.Any(x => x != null && !x.Hidden))
            {
                MessageBox.Show("На диаграмме нет видимых молекул для экспорта.", "Экспорт SVG",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Microsoft.Win32.SaveFileDialog dialog = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Экспорт диаграммы в SVG",
                Filter = "SVG изображение (*.svg)|*.svg",
                DefaultExt = ".svg",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = Path.GetFileNameWithoutExtension(FileName) + ".svg"
            };
            string energyDir = MainMenu.Config?.GetConfigValue("energy_dir");
            if (!string.IsNullOrWhiteSpace(energyDir) && Directory.Exists(energyDir))
                dialog.InitialDirectory = energyDir;

            if (dialog.ShowDialog() != true) return;
            try
            {
                Energies.ExportSvg(dialog.FileName);
                MessageBox.Show("Диаграмма экспортирована в SVG.", "Экспорт SVG",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось экспортировать диаграмму: {ex.Message}", "Экспорт SVG",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PrintBtn_Click(object sender, RoutedEventArgs e)
        {
            Energies.Print(this);
        }

        private void HideSelectedBtn_Click(object sender, RoutedEventArgs e)
        {
            List<EnergyElement> selected = Energies.SelectedElements;
            if (selected.Count == 0) return;
            foreach (EnergyElement element in selected)
                element.Hidden = !element.Hidden;
            Energies.Update();
            Save();
            MoleculesList.Items.Refresh();
        }

        private void DeleteSelectedBtn_Click(object sender, RoutedEventArgs e)
        {
            DeleteMolecules(Energies.SelectedElements);
        }

        private void MoleculeVisibility_Changed(object sender, RoutedEventArgs e)
        {
            CheckBox checkBox = sender as CheckBox;
            EnergyElement element = checkBox?.DataContext as EnergyElement;
            if (element == null || DB == null || !IsLoaded) return;
            element.Visible = checkBox.IsChecked == true;
            Energies.Update();
            Save();
            MoleculesList.Items.Refresh();
        }

        private void MoleculeDelete_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement button = sender as FrameworkElement;
            EnergyElement element = button?.DataContext as EnergyElement;
            if (element == null) return;
            DeleteMolecules(new List<EnergyElement> { element });
        }

        private void DeleteMolecules(IEnumerable<EnergyElement> elements)
        {
            List<EnergyElement> toDelete = elements == null
                ? new List<EnergyElement>()
                : elements.Where(x => x != null).Distinct().ToList();
            if (toDelete.Count == 0) return;

            string message = toDelete.Count == 1
                ? $"Удалить молекулу «{toDelete[0].Name}»? Это действие нельзя отменить."
                : $"Удалить выделенные молекулы ({toDelete.Count})? Это действие нельзя отменить.";
            if (MessageBox.Show(message, "Удаление молекул", MessageBoxButton.YesNo,
                    MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            foreach (EnergyElement element in toDelete)
            {
                element.Selected = false;
                if (DB != null && element.ID > 0)
                    DB.DeleteMolecule(element);
                Energies.Source.Remove(element);
            }
            Save();
            MoleculesList.Items.Refresh();
        }

        private void Save()
        {
            if (Energies == null || DB == null) return;

            DB.SaveParameter("fontsize", Energies.FontSize);
            DB.SaveParameter("black_style", Energies.StrictBlackStyle ? 1 : 0);

            foreach (EnergyElement EE in Energies.Source.Where(t => t.Modifyed).ToList())
                DB.SaveMolecule(EE);
        }

        private void LoadDiagram()
        {
            DB = EnergiesDB.Open(FileName);
            if (DB == null)
            {
                MessageBox.Show("Не удалось открыть файл диаграммы.", "Диаграмма энергий",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int defaultFontSize = MainMenu.Config != null
                ? MainMenu.Config.GetConfigValueInt("energy_fontsize")
                : 0;
            if (defaultFontSize < 10 || defaultFontSize > 40) defaultFontSize = 20;

            string FS = DB.LoadParameter("fontsize");
            if (FS == null)
            {
                DB.SaveParameter("fontsize", defaultFontSize);
                Energies.FontSize = defaultFontSize;
            }
            else
            {
                double parsed;
                if (double.TryParse(FS, out parsed))
                    Energies.FontSize = parsed;
                else
                    Energies.FontSize = defaultFontSize;
            }

            FontSizeSlider.Value = Energies.FontSize;

            bool strictBlackStyle = DB.LoadParameter("black_style") == "1";
            Energies.StrictBlackStyle = strictBlackStyle;
            BlackStyleToggle.IsChecked = strictBlackStyle;

            Energies.Source.Clear();
            using (DataTable dt = DB.ReadTable("SELECT `id` FROM `elements` ORDER BY `id`"))
            {
                if (dt != null)
                {
                    foreach (DataRow dr in dt.Rows)
                    {
                        EnergyElement element = DB.LoadMolecule(Convert.ToInt64(dr["id"]));
                        if (element != null)
                            Energies.Source.Add(element);
                    }
                }
            }

            Title = $"Диаграмма энергий — {Path.GetFileName(FileName)}";
            FileLabel.Text = Path.GetFileName(FileName);
            MoleculesList.Items.Refresh();
        }

        private void FontSize_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (Energies == null) return;
            Energies.FontSize = FontSizeSlider.Value;
            if (FS_Label != null) FS_Label.Text = $"{FontSizeSlider.Value:F1}";
            Energies.Update();
            Dispatcher.BeginInvoke(new SimpleDelegate(Save), null);
        }

        private void BlackStyleToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (Energies == null) return;
            Energies.StrictBlackStyle = BlackStyleToggle.IsChecked == true;
            if (DB != null && IsLoaded)
                Save();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && !(Keyboard.FocusedElement is TextBox))
            {
                DeleteMolecules(Energies.SelectedElements);
                e.Handled = true;
            }
        }
    }
}
