using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для MoleculeElement.xaml
    /// </summary>
    public partial class MoleculeElement : UserControl
    {
        private static readonly Brush ScientificHomoBrush = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0x89));
        private static readonly Brush ScientificLumoBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0x3A, 0x2E));
        private static readonly Brush ScientificArrowBrush = new SolidColorBrush(Color.FromRgb(0x37, 0x41, 0x51));
        private static readonly Brush ScientificTextBrush = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37));
        private static readonly Brush ScientificNameBrush = new SolidColorBrush(Color.FromRgb(0x11, 0x18, 0x27));

        private bool strictBlackStyle = false;

        public MoleculeElement()
        {
            InitializeComponent();
            ApplyStyle();
            SizeChanged += MoleculeElement_SizeChanged;
            Update();
        }

        /// <summary>
        /// Запрос на редактирование молекулы.
        /// </summary>
        public event EventHandler EditRequested;

        /// <summary>
        /// Запрос на скрытие/показ молекулы.
        /// </summary>
        public event EventHandler VisibilityRequested;

        /// <summary>
        /// Запрос на удаление молекулы.
        /// </summary>
        public event EventHandler DeleteRequested;

        private void MoleculeElement_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            Update();
        }

        protected EnergyElement source;
        protected double min;
        protected double max;
        protected double AvailableHeight;
        protected double Scale;
        protected double ImageText = 200;
        protected bool selected = false;

        /// <summary>
        /// Источник информации о молекуле.
        /// </summary>
        public EnergyElement Source
        {
            get => source;
            set
            {
                source = value;
                if (source != null)
                {
                    HOMO_Image.Source = source.HOMO.Picture;
                    LUMO_Image.Source = source.LUMO.Picture;
                    selected = source.Selected;
                }
                SelectedRect.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
                Update();
            }
        }

        /// <summary>
        /// Минимальное значение энергии
        /// </summary>
        public double Min
        {
            get => min;
            set
            {
                min = value;
                Update();
            }
        }

        /// <summary>
        /// Максимальное значение энергии
        /// </summary>
        public double Max
        {
            get => max;
            set
            {
                max = value;
                Update();
            }
        }

        public double ImageHeight
        {
            get => ImageText;
            set
            {
                ImageText = value;
                Update();
            }
        }

        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                if (source != null)
                    source.Selected = selected;
                SelectedRect.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
            }
        }

        /// <summary>
        /// Строгий чёрно-белый стиль оформления элементов диаграммы.
        /// Значение энергетической щели всегда остаётся чёрным.
        /// </summary>
        public bool StrictBlackStyle
        {
            get => strictBlackStyle;
            set
            {
                if (strictBlackStyle == value) return;
                strictBlackStyle = value;
                ApplyStyle();
            }
        }

        private void ApplyStyle()
        {
            Brush homoBrush = strictBlackStyle ? Brushes.Black : ScientificHomoBrush;
            Brush lumoBrush = strictBlackStyle ? Brushes.Black : ScientificLumoBrush;
            Brush arrowBrush = strictBlackStyle ? Brushes.Black : ScientificArrowBrush;
            Brush textBrush = strictBlackStyle ? Brushes.Black : ScientificTextBrush;
            Brush nameBrush = strictBlackStyle ? Brushes.Black : ScientificNameBrush;

            HOMO_Line.Stroke = homoBrush;
            LUMO_Line.Stroke = lumoBrush;
            Arrow_Line.Stroke = arrowBrush;
            Arrow_Up.Fill = arrowBrush;
            Arrow_Up.Stroke = arrowBrush;
            Arrow_Down.Fill = arrowBrush;
            Arrow_Down.Stroke = arrowBrush;
            HOMO_Label.Foreground = textBrush;
            LUMO_Label.Foreground = textBrush;
            Name_Label.Foreground = nameBrush;
            // Значение щели всегда чёрное, независимо от выбранного стиля.
            Delta_Label.Foreground = Brushes.Black;
            // Фон молекулярного блока всегда белый и без рамки: диаграмма
            // для статей должна выглядеть единым однотонным полем.
            CardBackground.Stroke = Brushes.Transparent;
            CardBackground.StrokeThickness = 0;
            SelectedRect.Stroke = strictBlackStyle ? Brushes.Black : ScientificHomoBrush;
        }

        /// <summary>
        /// Временно скрывает/показывает подсветку выделения при подготовке
        /// вывода для статьи (копирование, печать).
        /// </summary>
        public void SetOutputMode(bool output)
        {
            if (output)
                SelectedRect.Visibility = Visibility.Hidden;
            else
                SelectedRect.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
        }

        /// <summary>
        /// Обновить график
        /// </summary>
        public void Update()
        {
            if (Source == null) return;
            if (ActualHeight == 0) return;
            if (ActualWidth == 0) return;

            AvailableHeight = Math.Max(10, ActualHeight - ImageText * 2 -
                HOMO_Label.ActualHeight - LUMO_Label.ActualHeight -
                Name_Label.ActualHeight - 20);
            double Delta = Max - Min;
            if (Math.Abs(Delta) < 1e-9) Delta = 1;
            Scale = Delta / AvailableHeight;
            if (Math.Abs(Scale) < 1e-12) Scale = 1;

            HOMO_Line.X1 = ActualWidth / 4;
            HOMO_Line.X2 = HOMO_Line.X1 * 3;
            HOMO_Label.Content = Source.HOMO.EnergyString(4);
            HOMO_Label.FontSize = FontSize;
            HOMO_Line.Y1 = (Max - Source.HOMO.Energy) / Scale + ImageText + HOMO_Label.ActualHeight;
            HOMO_Line.Y2 = HOMO_Line.Y1;

            LUMO_Line.X1 = HOMO_Line.X1;
            LUMO_Line.X2 = HOMO_Line.X2;
            LUMO_Label.Content = Source.LUMO.EnergyString(4);
            LUMO_Label.FontSize = FontSize;
            LUMO_Line.Y1 = (Max - Source.LUMO.Energy) / Scale + ImageText + LUMO_Label.ActualHeight;
            LUMO_Line.Y2 = LUMO_Line.Y1;

            HOMO_Label.Margin = new Thickness(0, HOMO_Line.Y1, 0, 0);
            LUMO_Label.Margin = new Thickness(0, LUMO_Line.Y1 - LUMO_Label.ActualHeight, 0, 0);
            Delta_Label.Content = Source.GapString(4);
            Delta_Label.FontSize = FontSize * 1.25;
            Delta_Label.Margin = new Thickness(HOMO_Line.X1 + ActualWidth / 10,
                (HOMO_Line.Y1 - LUMO_Line.Y1 - Delta_Label.ActualHeight) / 2 + LUMO_Line.Y1, 0, 0);

            Arrow_Line.X1 = HOMO_Line.X1 + ActualWidth / 10;
            Arrow_Line.X2 = Arrow_Line.X1;
            Arrow_Line.Y1 = LUMO_Line.Y1;
            Arrow_Line.Y2 = HOMO_Line.Y1;

            Arrow_Up.Points = new PointCollection()
            {
                new Point(Arrow_Line.X1, LUMO_Line.Y1),
                new Point(Arrow_Line.X1 - ActualWidth / 40, LUMO_Line.Y1 + ActualWidth / 20),
                new Point(Arrow_Line.X1 + ActualWidth / 40, LUMO_Line.Y1 + ActualWidth / 20)
            };

            Arrow_Down.Points = new PointCollection()
            {
                new Point(Arrow_Line.X1, HOMO_Line.Y1),
                new Point(Arrow_Line.X1 - ActualWidth / 40, HOMO_Line.Y1 - ActualWidth / 20),
                new Point(Arrow_Line.X1 + ActualWidth / 40, HOMO_Line.Y1 - ActualWidth / 20)
            };

            HOMO_Image.Margin = new Thickness(0, HOMO_Label.Margin.Top + HOMO_Label.ActualHeight, 0, 0);
            LUMO_Image.Margin = new Thickness(0, LUMO_Label.Margin.Top - LUMO_Image.ActualHeight, 0, 0);
            HOMO_Image.MaxHeight = ImageText;
            LUMO_Image.MaxHeight = ImageText;

            Name_Label.Content = Source.Name;
            Name_Label.FontSize = FontSize;
            Name_Label.Margin = new Thickness(0, HOMO_Image.Margin.Top + HOMO_Image.ActualHeight + 20, 0, 0);

            SelectedRect.Visibility = selected ? Visibility.Visible : Visibility.Hidden;
        }

        private void ContextEdit_Click(object sender, RoutedEventArgs e)
        {
            EditRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ContextVisibility_Click(object sender, RoutedEventArgs e)
        {
            VisibilityRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ContextDelete_Click(object sender, RoutedEventArgs e)
        {
            DeleteRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
