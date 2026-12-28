using Microsoft.Win32;
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WinForms = System.Windows.Forms;

namespace Quantum
{
    /// <summary>
    /// Окно настроек программы, разбитых по группам генераторов.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private readonly SQLiteConfig Config;
        private bool initialized = false;

        public SettingsWindow(SQLiteConfig config)
        {
            InitializeComponent();
            Config = config;
            LoadValues();
            initialized = true;
            NavList.SelectedIndex = 0;
        }

        /// <summary>
        /// Показывает окно настроек в модальном режиме.
        /// </summary>
        public static bool ShowModal(Window owner, SQLiteConfig config)
        {
            SettingsWindow window = new SettingsWindow(config) { Owner = owner };
            return window.ShowDialog() == true;
        }

        private static string ValueOr(string value, string def)
        {
            return string.IsNullOrWhiteSpace(value) ? def : value;
        }

        private void LoadValues()
        {
            WorkDirTB.Text = Config.GetConfigValue("work_dir");
            ObabelTB.Text = ValueOr(Config.GetConfigValue("obabel_path"), "obabel.exe");

            // Шаблоны
            ProjectDirTB.Text = Config.GetConfigValue("project_dir");

            if (!Directory.Exists("Templates"))
                Directory.CreateDirectory("Templates");

            string currentTemplate = Config.GetConfigValue("template_dir");
            foreach (string dir in Directory.EnumerateDirectories("Templates").OrderBy(x => x))
                TemplateDirCB.Items.Add(Path.GetFileName(dir));
            if (!string.IsNullOrWhiteSpace(currentTemplate) && !TemplateDirCB.Items.Contains(currentTemplate))
                TemplateDirCB.Items.Add(currentTemplate);
            if (TemplateDirCB.Items.Contains(currentTemplate))
                TemplateDirCB.SelectedItem = currentTemplate;
            else if (TemplateDirCB.Items.Count > 0)
                TemplateDirCB.SelectedIndex = 0;

            using (DataTable dt = Config.ReadTable("SELECT * FROM `roots` ORDER BY `id`"))
            {
                if (dt != null)
                    foreach (DataRow dr in dt.Rows)
                        RootCB.Items.Add(dr["name"].ToString());
            }
            string currentRoot = Config.GetConfigValue("root");
            if (RootCB.Items.Contains(currentRoot))
                RootCB.SelectedItem = currentRoot;
            else if (RootCB.Items.Count > 0)
                RootCB.SelectedIndex = 0;

            SolventCB.Items.Add("(не выбран)");
            using (DataTable dt = Config.ReadTable("SELECT * FROM `solvents` WHERE `id`>0 ORDER BY `id`"))
            {
                if (dt != null)
                    foreach (DataRow dr in dt.Rows)
                        SolventCB.Items.Add(dr["name"].ToString());
            }
            string currentSolvent = Config.GetConfigValue("solvent");
            if (SolventCB.Items.Contains(currentSolvent))
                SolventCB.SelectedItem = currentSolvent;
            else
                SolventCB.SelectedIndex = 0;

            FromTB.Text = ValueOr(Config.GetConfigValue("from"), "1");
            ToTB.Text = ValueOr(Config.GetConfigValue("to"), "1");
            RB_List.IsChecked = Config.GetConfigValueBool("list");
            RB_Range.IsChecked = !Config.GetConfigValueBool("list");
            ListTextTB.Text = Config.GetConfigValue("list_text");
            AdditionalTB.Text = Config.GetConfigValue("additional");
            ChargesCB.IsChecked = Config.GetConfigValueBool("Charges");
            HessianCB.IsChecked = Config.GetConfigValueBool("numfreq");
            ConstBondCB.IsChecked = Config.GetConfigValueBool("const_bond");
            Atom1TB.Text = Config.GetConfigValue("ConstBondAtom1");
            Atom2TB.Text = Config.GetConfigValue("ConstBondAtom2");
            BondLengthTB.Text = Config.GetConfigValue("ConstBondLength");
            if (ConstBondRow != null)
                ConstBondRow.IsEnabled = ConstBondCB.IsChecked == true;

            // Ноды
            CollectionDirTB.Text = Config.GetConfigValue("collection_dir");
            PopulateNodeOrderers(Config.GetConfigValue("plw_orderer"));
            PopulateStorages(Config.GetConfigValueLong("plw_storage"));
            NodeChargeTB.Text = ValueOr(Config.GetConfigValue("plw_charge"), "0");
            NodeMultipletTB.Text = ValueOr(Config.GetConfigValue("plw_multiplet"), "1");

            // HOMO-LUMO
            EnergyDirTB.Text = Config.GetConfigValue("energy_dir");
            int fontSize = Config.GetConfigValueInt("energy_fontsize");
            if (fontSize < 10 || fontSize > 40) fontSize = 20;
            EnergyFontSlider.Value = fontSize;
            if (EnergyFontLabel != null)
                EnergyFontLabel.Text = fontSize.ToString();

            // AutoDock
            AutoDockDirTB.Text = Config.GetConfigValue("autodock_dir");
            AutoDockOrdererCB.Items.Add("(не выбран)");
            PopulateAutoDockOrderers(Config.GetConfigValue("autodock_orderer"));
            VinaPathTB.Text = Config.GetConfigValue("vina_path");
            VinaWorkingDirTB.Text = Config.GetConfigValue("vina_working_dir");
        }

        private void PopulateNodeOrderers(string preferred)
        {
            string previous = preferred;
            if (string.IsNullOrWhiteSpace(previous) && OrdererCB.SelectedItem != null)
                previous = OrdererCB.SelectedItem.ToString();

            OrdererCB.Items.Clear();
            string workDir = WorkDirTB.Text.Trim();
            if (!string.IsNullOrWhiteSpace(workDir) && Directory.Exists(workDir))
            {
                try
                {
                    foreach (string dir in Directory.EnumerateDirectories(workDir).OrderBy(x => x))
                        OrdererCB.Items.Add(Path.GetFileName(dir));
                }
                catch { }
            }
            if (!string.IsNullOrWhiteSpace(previous) && OrdererCB.Items.Contains(previous))
                OrdererCB.SelectedItem = previous;
            else if (OrdererCB.Items.Count > 0)
                OrdererCB.SelectedIndex = 0;
        }

        private void PopulateAutoDockOrderers(string preferred)
        {
            AutoDockOrdererCB.Items.Clear();
            AutoDockOrdererCB.Items.Add("(не выбран)");
            string autoDockDir = AutoDockDirTB.Text.Trim();
            if (!string.IsNullOrWhiteSpace(autoDockDir) && Directory.Exists(autoDockDir))
            {
                try
                {
                    foreach (string dir in Directory.EnumerateDirectories(autoDockDir).OrderBy(x => x))
                        AutoDockOrdererCB.Items.Add(Path.GetFileName(dir));
                }
                catch { }
            }
            if (!string.IsNullOrWhiteSpace(preferred) && AutoDockOrdererCB.Items.Contains(preferred))
                AutoDockOrdererCB.SelectedItem = preferred;
            else
                AutoDockOrdererCB.SelectedIndex = 0;
        }

        private void PopulateStorages(long preferredId)
        {
            StorageCB.Items.Clear();
            using (DataTable dt = Config.ReadTable("SELECT * FROM `roots` ORDER BY `id`"))
            {
                if (dt == null) return;
                foreach (DataRow dr in dt.Rows)
                {
                    Server server = new Server(dr);
                    StorageCB.Items.Add(server);
                    if (server.ID == preferredId)
                        StorageCB.SelectedItem = server;
                }
            }
            if (StorageCB.SelectedItem == null && StorageCB.Items.Count > 0)
                StorageCB.SelectedIndex = 0;
        }

        private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PanelGeneral == null) return;
            PanelGeneral.Visibility = Visibility.Collapsed;
            PanelTemplates.Visibility = Visibility.Collapsed;
            PanelNodes.Visibility = Visibility.Collapsed;
            PanelEnergy.Visibility = Visibility.Collapsed;
            PanelAutoDock.Visibility = Visibility.Collapsed;

            switch (NavList.SelectedIndex)
            {
                case 0: PanelGeneral.Visibility = Visibility.Visible; break;
                case 1: PanelTemplates.Visibility = Visibility.Visible; break;
                case 2:
                    PanelNodes.Visibility = Visibility.Visible;
                    if (initialized) PopulateNodeOrderers(null);
                    break;
                case 3: PanelEnergy.Visibility = Visibility.Visible; break;
                case 4:
                    PanelAutoDock.Visibility = Visibility.Visible;
                    if (initialized) PopulateAutoDockOrderers(null);
                    break;
            }
        }

        private static string PickFolder(string initial, string description)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = description;
                if (!string.IsNullOrWhiteSpace(initial) && Directory.Exists(initial))
                    dialog.SelectedPath = initial;
                return dialog.ShowDialog() == WinForms.DialogResult.OK ? dialog.SelectedPath : null;
            }
        }

        private static string PickFile(string initial, string title, string filter)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = title,
                Filter = filter,
                CheckFileExists = true,
                Multiselect = false
            };
            if (!string.IsNullOrWhiteSpace(initial))
            {
                try
                {
                    string dir = Path.GetDirectoryName(initial);
                    if (Directory.Exists(dir)) dialog.InitialDirectory = dir;
                    if (File.Exists(initial)) dialog.FileName = initial;
                }
                catch { }
            }
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        private TextBox GetTargetBox(object sender)
        {
            FrameworkElement element = sender as FrameworkElement;
            if (element?.Tag == null) return null;
            return FindName(element.Tag.ToString()) as TextBox;
        }

        private void BrowseFolder_Click(object sender, RoutedEventArgs e)
        {
            TextBox box = GetTargetBox(sender);
            if (box == null) return;
            string folder = PickFolder(box.Text, "Выберите директорию");
            if (folder != null) box.Text = folder;
        }

        private void BrowseFolderIntoWorkDir_Click(object sender, RoutedEventArgs e)
        {
            TextBox box = GetTargetBox(sender);
            if (box == null) return;
            string workDir = WorkDirTB.Text.Trim();
            string initial = box.Text;
            if (!Path.IsPathRooted(initial) && !string.IsNullOrWhiteSpace(workDir))
                initial = Path.Combine(workDir, initial);
            string folder = PickFolder(initial, "Выберите поддиректорию проекта");
            if (folder == null) return;

            if (!string.IsNullOrWhiteSpace(workDir))
            {
                try
                {
                    string fullWork = Path.GetFullPath(workDir).TrimEnd('\\') + "\\";
                    string fullFolder = Path.GetFullPath(folder);
                    if (fullFolder.StartsWith(fullWork, StringComparison.OrdinalIgnoreCase))
                        box.Text = fullFolder.Substring(fullWork.Length);
                    else
                        box.Text = fullFolder;
                    return;
                }
                catch { }
            }
            box.Text = folder;
        }

        private void BrowseObabel_Click(object sender, RoutedEventArgs e)
        {
            TextBox box = GetTargetBox(sender);
            if (box == null) return;
            string file = PickFile(box.Text, "Выберите obabel.exe",
                "Open Babel|obabel.exe|Исполняемые файлы (*.exe)|*.exe|Все файлы (*.*)|*.*");
            if (file != null) box.Text = file;
        }

        private void BrowseExecutable_Click(object sender, RoutedEventArgs e)
        {
            TextBox box = GetTargetBox(sender);
            if (box == null) return;
            string file = PickFile(box.Text, "Выберите vina.exe",
                "AutoDock Vina|vina*.exe|Исполняемые файлы (*.exe)|*.exe|Все файлы (*.*)|*.*");
            if (file != null) box.Text = file;
        }

        private void ConstBondCB_Checked(object sender, RoutedEventArgs e)
        {
            if (ConstBondRow == null) return;
            ConstBondRow.IsEnabled = ConstBondCB.IsChecked == true;
        }

        private void EnergyFontSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (EnergyFontLabel == null) return;
            EnergyFontLabel.Text = Math.Round(e.NewValue).ToString();
        }

        private bool EnsureDirectory(string path, string caption)
        {
            if (string.IsNullOrWhiteSpace(path) || Directory.Exists(path)) return true;
            MessageBoxResult result = MessageBox.Show(
                $"Директория «{path}» не существует. Создать её?", caption,
                MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (result == MessageBoxResult.Cancel) return false;
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    Directory.CreateDirectory(path);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось создать директорию: {ex.Message}", caption,
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }
            return true;
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(NodeChargeTB.Text.Trim(), out int nodeCharge))
            {
                MessageBox.Show("Некорректное значение заряда для нодового генератора.", "Настройки");
                return;
            }
            if (!int.TryParse(NodeMultipletTB.Text.Trim(), out int nodeMultiplet) || nodeMultiplet < 1)
            {
                MessageBox.Show("Мультиплетность должна быть целым числом не меньше 1.", "Настройки");
                return;
            }

            string workDir = WorkDirTB.Text.Trim();
            string energyDir = EnergyDirTB.Text.Trim();
            string autoDockDir = AutoDockDirTB.Text.Trim();
            string vinaWorkingDir = VinaWorkingDirTB.Text.Trim();

            if (!EnsureDirectory(workDir, "Настройки") ||
                !EnsureDirectory(energyDir, "Настройки") ||
                !EnsureDirectory(autoDockDir, "Настройки") ||
                !EnsureDirectory(vinaWorkingDir, "Настройки"))
                return;

            Config.SetConfigValue("work_dir", workDir);
            Config.SetConfigValue("obabel_path", ValueOr(ObabelTB.Text.Trim(), "obabel.exe"));

            // Шаблоны
            Config.SetConfigValue("project_dir", ProjectDirTB.Text.Trim());
            Config.SetConfigValue("template_dir", TemplateDirCB.SelectedItem?.ToString() ?? "");
            Config.SetConfigValue("root", RootCB.SelectedItem?.ToString() ?? "");
            Config.SetConfigValue("solvent", SolventCB.SelectedIndex > 0 ? SolventCB.SelectedItem.ToString() : "");
            Config.SetConfigValue("from", FromTB.Text.Trim());
            Config.SetConfigValue("to", ToTB.Text.Trim());
            Config.SetConfigValue("list", RB_List.IsChecked == true);
            Config.SetConfigValue("list_text", ListTextTB.Text);
            Config.SetConfigValue("additional", AdditionalTB.Text);
            Config.SetConfigValue("Charges", ChargesCB.IsChecked == true);
            Config.SetConfigValue("numfreq", HessianCB.IsChecked == true);
            Config.SetConfigValue("const_bond", ConstBondCB.IsChecked == true);
            Config.SetConfigValue("ConstBondAtom1", Atom1TB.Text.Trim());
            Config.SetConfigValue("ConstBondAtom2", Atom2TB.Text.Trim());
            Config.SetConfigValue("ConstBondLength", BondLengthTB.Text.Trim());

            // Ноды
            Config.SetConfigValue("collection_dir", CollectionDirTB.Text);
            Config.SetConfigValue("plw_orderer", OrdererCB.SelectedItem?.ToString() ?? "");
            Config.SetConfigValue("plw_storage", (StorageCB.SelectedItem as Server)?.ID ?? 0);
            Config.SetConfigValue("plw_charge", nodeCharge);
            Config.SetConfigValue("plw_multiplet", nodeMultiplet);

            // HOMO-LUMO
            Config.SetConfigValue("energy_dir", energyDir);
            Config.SetConfigValue("energy_fontsize", (int)Math.Round(EnergyFontSlider.Value));

            // AutoDock
            Config.SetConfigValue("autodock_dir", autoDockDir);
            Config.SetConfigValue("autodock_orderer",
                AutoDockOrdererCB.SelectedIndex > 0 ? AutoDockOrdererCB.SelectedItem.ToString() : "");
            Config.SetConfigValue("vina_path", VinaPathTB.Text.Trim());
            Config.SetConfigValue("vina_working_dir", vinaWorkingDir);

            MessageBox.Show("Настройки сохранены.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }

        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
