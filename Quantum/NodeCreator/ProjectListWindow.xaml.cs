using Microsoft.Win32;
using Quantum.General;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WinForms = System.Windows.Forms;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для ProjectListWindow.xaml
    /// </summary>
    public partial class ProjectListWindow : Window
    {
        private readonly SQLiteDataBase DB;
        private bool isGenerating = false;
        private SQLiteConfig Config => (SQLiteConfig)DB;

        public ProjectListWindow(SQLiteDataBase db)
        {
            InitializeComponent();

            DB = db;
            List<Project> Projects = Project.GetProjects(DB);
            foreach (Project P in Projects)
                ProjectsList.Items.Add(P);
            ParamGrid.Visibility = ProjectsList.SelectedItem == null ? Visibility.Hidden : Visibility.Visible;
        }

        private void ProjectsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (((ListBox)sender).SelectedItem == null)
            {
                ParamGrid.Visibility = Visibility.Hidden;
                return;
            }
            ParamGrid.Visibility = Visibility.Visible;
            ProjectNameTextBlock.Text = ((Project)((ListBox)sender).SelectedItem).Title;
            DesciptionTextBlock.Text = ((Project)((ListBox)sender).SelectedItem).Description;
        }

        private void SetGenerationMode(Visibility range, Visibility list, Visibility chemDraw)
        {
            if (GenRangeSP == null) return;
            GenRangeSP.Visibility = range;
            GenListGrid.Visibility = list;
            ChemDrawGrid.Visibility = chemDraw;
        }

        private void RadioButton_Checked(object sender, RoutedEventArgs e)
        {
            SetGenerationMode(Visibility.Collapsed, Visibility.Visible, Visibility.Collapsed);
        }

        private void RadioButton_Checked_1(object sender, RoutedEventArgs e)
        {
            SetGenerationMode(Visibility.Visible, Visibility.Collapsed, Visibility.Collapsed);
        }

        private void RB_ChemDraw_Checked(object sender, RoutedEventArgs e)
        {
            SetGenerationMode(Visibility.Collapsed, Visibility.Collapsed, Visibility.Visible);
        }

        private bool EnsureWorkDir()
        {
            string workDir = Config.GetConfigValue("work_dir");
            if (!string.IsNullOrWhiteSpace(workDir) && Directory.Exists(workDir))
                return true;

            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = "Выберите рабочую директорию (корень папок заказчиков)";
                if (!string.IsNullOrWhiteSpace(workDir) && Directory.Exists(workDir))
                    dialog.SelectedPath = workDir;
                WinForms.DialogResult result = dialog.ShowDialog();
                if (result == WinForms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
                {
                    Config.SetConfigValue("work_dir", dialog.SelectedPath);
                    return true;
                }
            }
            return false;
        }

        private void RefreshOrderers(string preferred = null)
        {
            OrdererCB.Items.Clear();
            string workDir = Config.GetConfigValue("work_dir");
            if (!Directory.Exists(workDir))
            {
                return;
            }
            foreach (string orderer in Directory.EnumerateDirectories(workDir).OrderBy(x => x))
                OrdererCB.Items.Add(Path.GetFileName(orderer));

            if (!string.IsNullOrWhiteSpace(preferred) && OrdererCB.Items.Contains(preferred))
                OrdererCB.SelectedItem = preferred;
            else if (OrdererCB.Items.Count > 0)
                OrdererCB.SelectedIndex = 0;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (!EnsureWorkDir())
            {
                StatusText.Text = "Не выбрана рабочая директория.";
                return;
            }

            RefreshOrderers(Config.GetConfigValue("plw_orderer"));
            CollectionTB.Text = Config.GetConfigValue("collection_dir");

            string charge = Config.GetConfigValue("plw_charge");
            string multiplet = Config.GetConfigValue("plw_multiplet");
            if (!string.IsNullOrWhiteSpace(charge)) ChargeTB.Text = charge;
            if (!string.IsNullOrWhiteSpace(multiplet)) MultipletTB.Text = multiplet;

            SetComboBox(SolventCB, "SELECT * FROM `solvents` WHERE `id`>0");

            long StorageID = Config.GetConfigValueLong("plw_storage");
            using (DataTable dt = DB.ReadTable("SELECT * FROM `roots`"))
            {
                if (dt == null) return;
                foreach (DataRow dr in dt.Rows)
                {
                    Server CurStorage = new Server(dr);
                    StorageCB.Items.Add(CurStorage);
                    if (CurStorage.ID == StorageID)
                        StorageCB.SelectedItem = CurStorage;
                }
            }
            if (StorageCB.SelectedItem == null && StorageCB.Items.Count > 0)
                StorageCB.SelectedIndex = 0;

            StatusText.Text = "Выберите проект и параметры расчёта.";
        }

        private void SetComboBox(ComboBox CB, string Query)
        {
            using (DataTable dt = DB.ReadTable(Query))
            {
                if (dt == null) return;
                foreach (DataRow dr in dt.Rows)
                    CB.Items.Add(new TitleCodePair(dr.Field<string>("name"), dr.Field<string>("code")) { ID = dr.Field<long>("id") });
            }
            if (CB.Items.Count > 0)
                CB.SelectedIndex = 0;
        }

        private void SetGenerating(bool value)
        {
            isGenerating = value;
            GenerateBtn.IsEnabled = !value;
            AddChemDrawBtn.IsEnabled = !value;
            DeleteChemDrawBtn.IsEnabled = !value;
            AddOrdererBtn.IsEnabled = !value;
            ProjectsList.IsEnabled = !value;
            OrdererCB.IsEnabled = !value;
            Mouse.OverrideCursor = value ? Cursors.AppStarting : null;
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            if (isGenerating) return;
            if (ProjectsList.SelectedItem == null)
            {
                MessageBox.Show("Выберите проект.", "Генерация расчётов");
                return;
            }
            if (OrdererCB.SelectedItem == null)
            {
                MessageBox.Show("Выберите заказчика или создайте новую директорию заказчика кнопкой «+».",
                    "Генерация расчётов");
                return;
            }
            if (StorageCB.SelectedItem == null)
            {
                MessageBox.Show("Выберите файловое хранилище.", "Генерация расчётов");
                return;
            }
            if (SolventCB.SelectedItem == null)
            {
                MessageBox.Show("Выберите растворитель.", "Генерация расчётов");
                return;
            }
            if (!EnsureWorkDir()) return;

            if (!int.TryParse(ChargeTB.Text.Trim(), out int charge))
            {
                MessageBox.Show("Некорректное значение заряда.", "Генерация расчётов");
                return;
            }
            if (!int.TryParse(MultipletTB.Text.Trim(), out int multiplet) || multiplet < 1)
            {
                MessageBox.Show("Мультиплетность должна быть целым числом не меньше 1.", "Генерация расчётов");
                return;
            }

            string orderer = OrdererCB.SelectedItem.ToString();
            string collection = CollectionTB.Text.Trim();
            long solventId = ((TitleCodePair)SolventCB.SelectedItem).ID;
            Server storage = StorageCB.SelectedItem as Server;

            NodePanel NP = new NodePanel();
            Project project = (Project)ProjectsList.SelectedItem;
            Node Input = Node.LoadFromDB(DB, project.Input);
            if (Input == null)
            {
                MessageBox.Show("Не удалось загрузить входной узел проекта.", "Генерация расчётов");
                return;
            }
            NP.Children.Add(Input);
            Input.LoadChildren();

            Sygnal MainSygnal = Input.StartSygnal();
            if (MainSygnal == null)
            {
                MessageBox.Show("В проекте нет корректного входного узла.", "Генерация расчётов");
                return;
            }

            if (RB_ChemDraw.IsChecked == true)
            {
                await GenerateChemDrawAsync(MainSygnal, orderer, collection, charge, multiplet, solventId, storage);
                return;
            }

            SetGenerating(true);
            try
            {
                if (RB_Range.IsChecked == true)
                {
                    int From = 1;
                    int To = 1;
                    try
                    {
                        From = Convert.ToInt32(GenRangeFromTB.Text);
                        To = Convert.ToInt32(GenRangeToTB.Text);
                    }
                    catch
                    {
                        MessageBox.Show("Неправильное значение для диапазона.", "Генерация расчётов");
                        return;
                    }

                    for (int i = From; i <= To; i++)
                        CreateNewCount(MainSygnal, $"{i:00}", orderer, collection, charge, multiplet, solventId, storage);
                }
                else if (RB_List.IsChecked == true)
                {
                    foreach (object Line in CountList.Items)
                    {
                        string name = Line?.ToString();
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        CreateNewCount(MainSygnal, name, orderer, collection, charge, multiplet, solventId, storage);
                    }
                }
                StatusText.Text = "Расчётные файлы созданы.";
                MessageBox.Show("Файлы созданы успешно", "Работа завершена");
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка генерации.";
                MessageBox.Show($"Ошибка при создании файлов: {ex.Message}", "Генерация расчётов",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetGenerating(false);
            }
        }

        private string CreateNewCount(Sygnal MainSygnal, string CountName, string orderer,
            string collection, int charge, int multiplet, long solventId, Server storage)
        {
            string workDir = Config.GetConfigValue("work_dir");
            string dir = Path.Combine(workDir, orderer, collection, CountName);
            string task = orderer + "/" + collection.Replace('\\', '/') + "/" + CountName.Replace('\\', '/');
            MainSygnal.MakeRun(dir, task, Config, storage, charge, multiplet, solventId);
            foreach (Sygnal S in MainSygnal.GetChildren())
                S.MakeRun(dir, task, Config, storage, charge, multiplet, solventId);
            return dir;
        }

        private sealed class ChemDrawJob
        {
            public ChemDrawFile File;
            public string Directory;
            public string Name;
        }

        private async Task GenerateChemDrawAsync(Sygnal MainSygnal, string orderer, string collection,
            int charge, int multiplet, long solventId, Server storage)
        {
            List<ChemDrawFile> files = ChemDrawList.Items.Cast<ChemDrawFile>().ToList();
            if (files.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы один файл ChemDraw (*.cdx, *.cdxml).", "Генерация из ChemDraw");
                return;
            }

            string obabel = Config.GetConfigValue("obabel_path");
            if (!OpenBabel.IsAvailable(obabel))
            {
                MessageBox.Show(
                    "Open Babel (obabel.exe) не найден.\n\nУкажите путь к obabel.exe в окне «Настройки» → «Общие» " +
                    "или добавьте каталог Open Babel в переменную PATH.",
                    "Генерация из ChemDraw", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetGenerating(true);
            try
            {
                List<ChemDrawJob> jobs = new List<ChemDrawJob>();
                HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (ChemDrawFile file in files)
                {
                    string baseName = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FullPath));
                    string name = baseName;
                    int suffix = 2;
                    while (usedNames.Contains(name))
                        name = $"{baseName}_{suffix++}";
                    usedNames.Add(name);

                    StatusText.Text = $"Создание файлов расчёта для «{file.Name}»…";
                    string dir = CreateNewCount(MainSygnal, name, orderer, collection, charge, multiplet, solventId, storage);
                    jobs.Add(new ChemDrawJob { File = file, Directory = dir, Name = name });
                }

                List<string> failed = new List<string>();
                int success = 0;
                IProgress<string> progress = new Progress<string>(message => StatusText.Text = message);

                await Task.Run(() =>
                {
                    int processed = 0;
                    foreach (ChemDrawJob job in jobs)
                    {
                        processed++;
                        string output = Path.Combine(job.Directory, "INPUT.xyz");
                        string error = null;
                        try
                        {
                            if (File.Exists(output)) File.Delete(output);
                            progress.Report($"Преобразование {processed}/{jobs.Count}: {job.File.Name} → INPUT.xyz…");

                            int code = OpenBabel.ConvertToXYZ3D(job.File.FullPath, output, obabel);
                            if (code != 0 || !IsValidXyz(output))
                            {
                                error = code != 0
                                    ? $"код выхода {code}; {(OpenBabel.LastError ?? "").Trim()}"
                                    : "Open Babel создал некорректный XYZ-файл";
                                try { if (File.Exists(output)) File.Delete(output); } catch { }
                            }
                            else
                            {
                                // Формат XYZ: строка 0 — число атомов, строка 1 — комментарий/имя молекулы.
                                // Имя молекулы записываем только в строку комментария, не затрагивая
                                // первую строку с числом атомов.
                                string[] lines = File.ReadAllLines(output);
                                if (lines.Length > 2)
                                {
                                    lines[1] = job.Name;
                                    File.WriteAllLines(output, lines, new UTF8Encoding(false));
                                }
                                success++;
                            }
                        }
                        catch (Exception ex)
                        {
                            error = ex.Message;
                            try { if (File.Exists(output)) File.Delete(output); } catch { }
                        }

                        if (error != null)
                        {
                            lock (failed)
                                failed.Add($"{job.File.Name}: {error}");
                        }
                    }
                });

                if (failed.Count > 0)
                {
                    StatusText.Text = $"Готово: {success} из {jobs.Count}. Ошибок: {failed.Count}.";
                    string details = string.Join(Environment.NewLine, failed.Take(8));
                    if (failed.Count > 8) details += Environment.NewLine + $"…и ещё {failed.Count - 8}";
                    MessageBox.Show(
                        $"Не удалось преобразовать {failed.Count} файл(ов):{Environment.NewLine}{details}" +
                        $"{Environment.NewLine}{Environment.NewLine}Проверьте, что файлы корректны и Open Babel поддерживает их формат.",
                        "Генерация из ChemDraw", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    StatusText.Text = $"Создано расчётов: {success}. Файлы INPUT.xyz сформированы.";
                    MessageBox.Show(
                        $"Расчётные файлы созданы: {success}.{Environment.NewLine}" +
                        "Для каждого ChemDraw-файла в папке расчёта сформирован INPUT.xyz с 3D-структурой.",
                        "Работа завершена");
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка генерации из ChemDraw.";
                MessageBox.Show($"Ошибка при генерации: {ex.Message}", "Генерация из ChemDraw",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetGenerating(false);
            }
        }

        /// <summary>
        /// Проверяет, что XYZ-файл содержит корректное число атомов и координаты.
        /// </summary>
        private static bool IsValidXyz(string path)
        {
            if (!File.Exists(path)) return false;
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 3) return false;
            int atoms;
            // Стандартный XYZ: первая строка — количество атомов, вторая — комментарий.
            if (!int.TryParse(lines[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out atoms) || atoms <= 0)
                return false;
            if (lines.Length < atoms + 2) return false;
            for (int i = 2; i < atoms + 2; i++)
            {
                string[] parts = lines[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4) return false;
                double x, y, z;
                if (!double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                    !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                    !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    return false;
            }
            return true;
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Molecule";
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = name.Trim().Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            string result = new string(chars).Trim().TrimEnd('.');
            return string.IsNullOrWhiteSpace(result) ? "Molecule" : result;
        }

        private void AddChemDrawFiles(IEnumerable<string> paths)
        {
            List<ChemDrawFile> existing = ChemDrawList.Items.Cast<ChemDrawFile>().ToList();
            int added = 0;
            int skipped = 0;
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) continue;
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".cdx" && ext != ".cdxml")
                {
                    skipped++;
                    continue;
                }
                if (existing.Any(x => string.Equals(x.FullPath, path, StringComparison.OrdinalIgnoreCase)))
                    continue;
                ChemDrawFile file = new ChemDrawFile(path);
                ChemDrawList.Items.Add(file);
                existing.Add(file);
                added++;
            }
            if (skipped > 0)
                StatusText.Text = $"Пропущено неподходящих файлов: {skipped}. Поддерживаются *.cdx и *.cdxml.";
            else if (added > 0)
                StatusText.Text = $"Добавлено файлов ChemDraw: {added}. Всего: {ChemDrawList.Items.Count}.";
        }

        private void AddChemDrawBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите файлы ChemDraw",
                Filter = "ChemDraw (*.cdx;*.cdxml)|*.cdx;*.cdxml|Все файлы (*.*)|*.*",
                Multiselect = true,
                CheckFileExists = true
            };
            if (dialog.ShowDialog() == true)
                AddChemDrawFiles(dialog.FileNames);
        }

        private void DeleteChemDrawBtn_Click(object sender, RoutedEventArgs e)
        {
            foreach (object item in ChemDrawList.SelectedItems.Cast<object>().ToList())
                ChemDrawList.Items.Remove(item);
        }

        private void ChemDrawList_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            e.Handled = true;
        }

        private void ChemDrawList_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null)
            {
                // Папки не поддерживаем — берём только файлы.
                AddChemDrawFiles(files.Where(File.Exists));
            }
            e.Handled = true;
        }

        private void AddOrdererBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureWorkDir()) return;
            string workDir = Config.GetConfigValue("work_dir");
            string name = AddParam.AddString("Новый заказчик", "Название папки заказчика");
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();

            if (name == "." || name == ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                name.Contains("\\") || name.Contains("/"))
            {
                MessageBox.Show("Недопустимое имя папки заказчика.", "Новый заказчик",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string path = Path.Combine(workDir, name);
            try
            {
                Directory.CreateDirectory(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось создать директорию: {ex.Message}", "Новый заказчик",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            RefreshOrderers(name);
            Config.SetConfigValue("plw_orderer", name);
            StatusText.Text = $"Создана директория заказчика: {name}";
        }

        private void EditProject_Click(object sender, RoutedEventArgs e)
        {
            if (ProjectsList.SelectedItem == null) return;
            ShowInTaskbar = false;
            ProjectEdit.Edit(DB, ((Project)ProjectsList.SelectedItem).ID);
            ShowInTaskbar = true;
            ((Project)ProjectsList.SelectedItem).Update();
            ProjectsList.Items.Refresh();
            ProjectNameTextBlock.Text = ((Project)ProjectsList.SelectedItem).Title;
            DesciptionTextBlock.Text = ((Project)ProjectsList.SelectedItem).Description;
        }

        private void AddProject_Click(object sender, RoutedEventArgs e)
        {
            Project NewProject = Project.New(DB);
            NewProject.Title = "Новый проект";
            NewProject.Input = DB.Insert("INSERT INTO `nodes` (`type`, `name`, `parent`, `comment`, `job`, `pos_x`, `pos_y`) VALUES (0, 'INPUT', 0, '', 0, 100.0, 100.0)");
            ShowInTaskbar = false;
            ProjectEdit.Edit(DB, NewProject.ID);
            ShowInTaskbar = true;
            NewProject.Update();
            ProjectsList.Items.Add(NewProject);
        }

        private void DeleteProject_Click(object sender, RoutedEventArgs e)
        {
            if (ProjectsList.SelectedItem == null) return;
            if (MessageBox.Show($"Вы действительно хотите удалить проект {ProjectsList.SelectedItem}? Отменить это будет невозможно", "Удаление проекта", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;
            ((Project)ProjectsList.SelectedItem).DeleteProject();
            ProjectsList.Items.Remove(ProjectsList.SelectedItem);
        }

        private void NumbersTB_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void AddCountBtn_Click(object sender, RoutedEventArgs e)
        {
            string Task = AddParam.AddString("Добавить расчётное задание");
            if (Task == null) return;
            CountList.Items.Add(Task);
        }

        private void DeleteCountBtn_Click(object sender, RoutedEventArgs e)
        {
            CountList.Items.Remove(CountList.SelectedItem);
        }

        private void OrdererCB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DB == null || OrdererCB.SelectedItem == null) return;
            Config.SetConfigValue("plw_orderer", OrdererCB.SelectedItem as string);
        }

        private void StorageCB_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Server server = StorageCB.SelectedItem as Server;
            if (DB != null && server != null)
                Config.SetConfigValue("plw_storage", server.ID);
        }

        private void CollectionTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (DB == null || CollectionTB == null) return;
            Config.SetConfigValue("collection_dir", CollectionTB.Text);
        }

        private void ChargeTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (DB == null || ChargeTB == null) return;
            Config.SetConfigValue("plw_charge", ChargeTB.Text.Trim());
        }

        private void MultipletTB_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (DB == null || MultipletTB == null) return;
            Config.SetConfigValue("plw_multiplet", MultipletTB.Text.Trim());
        }
    }

    /// <summary>
    /// Файл ChemDraw, выбранный для пакетной генерации расчётов.
    /// </summary>
    public class ChemDrawFile
    {
        public string FullPath { get; }
        public string Name => Path.GetFileName(FullPath);

        public ChemDrawFile(string fullPath)
        {
            FullPath = fullPath;
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
