using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для Diagram.xaml
    /// </summary>
    public partial class Diagram : UserControl
    {
        protected Brush diagrambackground;
        protected Brush legendbackground;
        protected ObservableCollection<EnergyElement> source = new ObservableCollection<EnergyElement>();
        protected List<MoleculeElement> Elements = new List<MoleculeElement>();
        protected double MinEnergy = -1;
        protected double MaxEnergy = 0;
        protected double elementwidth = 200;
        private bool strictBlackStyle = false;

        public delegate void UpdateEvent(object sender);
        public event UpdateEvent Updated;

        /// <summary>
        /// Событие после редактирования молекулы (для сохранения в файл).
        /// </summary>
        public event Action<EnergyElement> MoleculeEdited;

        /// <summary>
        /// Событие после изменения видимости молекулы.
        /// </summary>
        public event Action<EnergyElement> MoleculeVisibilityChanged;

        /// <summary>
        /// Запрос на удаление молекулы (с подтверждением обрабатывает окно диаграммы).
        /// </summary>
        public event Action<EnergyElement> MoleculeDeleteRequested;

        /// <summary>
        /// Цвет фона основного пространства диаграммы
        /// </summary>
        public Brush DiagramBackground
        {
            get => diagrambackground;
            set
            {
                diagrambackground = value;
                Field.Background = diagrambackground ?? Brushes.White;
            }
        }

        /// <summary>
        /// Цвет фона легенды диаграммы
        /// </summary>
        public Brush LegendBackground
        {
            get => legendbackground;
            set
            {
                legendbackground = value;
                Legend.Background = legendbackground;
            }
        }

        /// <summary>
        /// Список соединений
        /// </summary>
        public ObservableCollection<EnergyElement> Source
        {
            get => source;
            set
            {
                if (source != null)
                    source.CollectionChanged -= Source_CollectionChanged;
                source = value ?? new ObservableCollection<EnergyElement>();
                source.CollectionChanged += Source_CollectionChanged;
                Update();
            }
        }

        public double ElementWidth
        {
            get => elementwidth;
            set
            {
                elementwidth = value;
                Update();
            }
        }

        /// <summary>
        /// Строгий чёрно-белый стиль оформления диаграммы (кроме значений щелей —
        /// они всегда отображаются чёрным).
        /// </summary>
        public bool StrictBlackStyle
        {
            get => strictBlackStyle;
            set
            {
                if (strictBlackStyle == value) return;
                strictBlackStyle = value;
                foreach (MoleculeElement ME in Elements)
                    ME.StrictBlackStyle = strictBlackStyle;
            }
        }

        /// <summary>
        /// Выделенные молекулы на диаграмме.
        /// </summary>
        public List<EnergyElement> SelectedElements
        {
            get => Source.Where(x => x != null && x.Selected).ToList();
        }

        public Diagram()
        {
            InitializeComponent();
            source.CollectionChanged += Source_CollectionChanged;
        }

        private void Source_CollectionChanged(object sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            Update();
        }

        /// <summary>
        /// Обновляет диаграмму. Скрытые молекулы в отрисовке не участвуют,
        /// но остаются в коллекции Source и сохраняются в файле.
        /// </summary>
        public void Update()
        {
            if (Field == null) return;

            Field.Children.Clear();
            Elements.Clear();

            List<EnergyElement> visible = Source.Where(x => x != null && !x.Hidden).ToList();
            SetMinMax(visible);

            foreach (EnergyElement EE in visible)
            {
                MoleculeElement ME = new MoleculeElement();
                ME.MouseDoubleClick += OnDblClick;
                ME.MouseLeftButtonDown += ME_MouseLeftButtonDown;
                ME.EditRequested += (s, e) => EditMolecule(ME);
                ME.VisibilityRequested += (s, e) => ToggleMoleculeVisibility(ME);
                ME.DeleteRequested += (s, e) => MoleculeDeleteRequested?.Invoke(ME.Source);

                Field.Children.Add(ME);
                Elements.Add(ME);

                ME.Source = EE;
                ME.StrictBlackStyle = StrictBlackStyle;
                ME.Min = MinEnergy;
                ME.Max = MaxEnergy;
                ME.FontSize = FontSize;
                ME.Selected = EE.Selected;
                ME.Update();
            }

            Field.UpdateLayout();
            foreach (MoleculeElement ME in Elements)
                ME.Update();

            Updated?.Invoke(this);
        }

        private void ME_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount != 1) return;
            MoleculeElement ME = sender as MoleculeElement;
            if (ME == null) return;
            ME.Selected = !ME.Selected;
        }

        /// <summary>
        /// Определение минимального и максимального значения энергии среди видимых молекул.
        /// </summary>
        protected void SetMinMax(List<EnergyElement> visible)
        {
            if (visible == null || visible.Count == 0)
            {
                MinEnergy = -1;
                MaxEnergy = 1;
                return;
            }

            MinEnergy = visible.Min(EE => Math.Min(EE.HOMO.Energy, EE.LUMO.Energy));
            MaxEnergy = visible.Max(EE => Math.Max(EE.HOMO.Energy, EE.LUMO.Energy));
            if (MaxEnergy - MinEnergy < 1e-6)
                MaxEnergy = MinEnergy + 1;
        }

        /// <summary>
        /// Копирует готовую диаграмму в буфер обмена как изображение.
        /// </summary>
        public void CopyBitmapImageToClipboard()
        {
            foreach (MoleculeElement ME in Elements)
                ME.SetOutputMode(true);
            try
            {
                WPF_to_WMF_Converter.CopyUIElementToClipboard(Field, 3);
            }
            finally
            {
                foreach (MoleculeElement ME in Elements)
                    ME.SetOutputMode(false);
            }
        }

        /// <summary>
        /// Экспорт диаграммы в векторный файл SVG.
        /// </summary>
        public void ExportSvg(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return;
            UpdateLayout();
            Field.UpdateLayout();
            string svg = DiagramSvgExporter.Export(Field);
            File.WriteAllText(fileName, svg, new UTF8Encoding(false));
        }

        /// <summary>
        /// Печать диаграммы с вписыванием в страницу.
        /// </summary>
        public void Print(Window Owner)
        {
            PrintDialog printDlg = new PrintDialog();
            if (printDlg.ShowDialog() != true) return;

            foreach (MoleculeElement ME in Elements)
                ME.SetOutputMode(true);
            try
            {
                double pageWidth = printDlg.PrintableAreaWidth;
                double pageHeight = printDlg.PrintableAreaHeight;
                double contentWidth = Math.Max(Field.ActualWidth, 1);
                double contentHeight = Math.Max(Field.ActualHeight, 1);
                double scale = Math.Min(pageWidth / contentWidth, pageHeight / contentHeight);
                if (double.IsNaN(scale) || double.IsInfinity(scale) || scale <= 0) scale = 1;

                DrawingVisual visual = new DrawingVisual();
                using (DrawingContext dc = visual.RenderOpen())
                {
                    dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, pageWidth, pageHeight));
                    VisualBrush vb = new VisualBrush(Field) { Stretch = Stretch.Uniform };
                    dc.DrawRectangle(vb, null, new Rect(0, 0, contentWidth * scale, contentHeight * scale));
                }
                printDlg.PrintVisual(visual, "Диаграмма энергий");
            }
            finally
            {
                foreach (MoleculeElement ME in Elements)
                    ME.SetOutputMode(false);
            }
        }

        private void OnDblClick(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                EditMolecule(sender as MoleculeElement);
        }

        private void EditMolecule(MoleculeElement ME)
        {
            if (ME == null || ME.Source == null) return;
            EnergyElement edited = MoleculeEdit.Edit(ME.Source);
            if (edited == null) return;
            Update();
            MoleculeEdited?.Invoke(edited);
        }

        private void ToggleMoleculeVisibility(MoleculeElement ME)
        {
            if (ME == null || ME.Source == null) return;
            ME.Source.Hidden = !ME.Source.Hidden;
            Update();
            MoleculeVisibilityChanged?.Invoke(ME.Source);
        }
    }
}
