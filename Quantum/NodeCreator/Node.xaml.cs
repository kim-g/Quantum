using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для Node.xaml
    /// </summary>
    public partial class Node : System.Windows.Controls.UserControl
    {
        #region Внутренние переменные
        private Node parent;
        private ObservableCollection<Node> children = new ObservableCollection<Node>();
        private bool hasparent = true;
        private bool haschildren = true;
        private Brush parentbrush = new SolidColorBrush(Colors.Red);
        private Brush linebrush = new SolidColorBrush(Color.FromRgb(0x7C, 0x8A, 0xA5));
        private Point StartDrag;
        private string NameText;
        private string InfoText;
        private NodeType type = NodeType.Optimization;
        private long id = 0;
        private SQLiteDataBase DB;
        private Job job;
        private bool selected = false;
        private bool Moving = false;
        private bool SingleSelection = false;
        private List<Line> ChildrenLines = new List<Line>();
        private bool? parallelrun = null;

        #region Цвета кистей
        private static byte MainColor1 = 0xE6;
        private static byte MainColor2 = 0x83;
        private static byte MainColor3 = 0x4D;
        private static byte MainColor4 = 0x2B;
        private static byte SubColor1 = 0x34;
        private static byte SubColor2 = 0x1D;
        private static byte SubColor3 = 0x11;
        private static byte SubColor4 = 0x0A;
        private static byte SelectedColor1 = 0xFF;
        private static byte SelectedColor2 = 0xA3;
        private static byte SelectedColor3 = 0x6D;
        private static byte SelectedColor4 = 0x4B;
        #endregion
        #endregion

        #region Кисти
        private static Brush InputBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(MainColor1,MainColor1,0x00), 0.0),
            new GradientStop(Color.FromRgb(MainColor2,MainColor2,0x00), 0.063),
            new GradientStop(Color.FromRgb(MainColor3,MainColor3,0x00), 0.937),
            new GradientStop(Color.FromRgb(MainColor4,MainColor4,0x00), 1.0)
        }), 90);
        private static Brush OptimizationBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>() 
        { 
            new GradientStop(Color.FromRgb(SubColor1,MainColor1,0x00), 0.0),
            new GradientStop(Color.FromRgb(SubColor2,MainColor2,0x00), 0.063),
            new GradientStop(Color.FromRgb(SubColor3,MainColor3,0x00), 0.937),
            new GradientStop(Color.FromRgb(SubColor4,MainColor4,0x00), 1.0)
        }), 90);
        private static Brush StopBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(MainColor1,SubColor1,0x00), 0.0),
            new GradientStop(Color.FromRgb(MainColor2,SubColor2,0x00), 0.063),
            new GradientStop(Color.FromRgb(MainColor3,SubColor3,0x00), 0.937),
            new GradientStop(Color.FromRgb(MainColor4,SubColor4,0x00), 1.0)
        }), 90);
        private static Brush CommentBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(0x00,0x00,MainColor1), 0.0),
            new GradientStop(Color.FromRgb(0x00,0x00,MainColor2), 0.063),
            new GradientStop(Color.FromRgb(0x00,0x00,MainColor3), 0.937),
            new GradientStop(Color.FromRgb(0x00,0x00,MainColor4), 1.0)
        }), 90);
        private static Brush RunBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(MainColor1,0x00,MainColor1), 0.0),
            new GradientStop(Color.FromRgb(MainColor2,0x00,MainColor2), 0.063),
            new GradientStop(Color.FromRgb(MainColor3,0x00,MainColor3), 0.937),
            new GradientStop(Color.FromRgb(MainColor4,0x00,MainColor4), 1.0)
        }), 90);
        private static Brush OptimizationSelectedBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(SubColor1,SelectedColor1,0x00), 0.0),
            new GradientStop(Color.FromRgb(SubColor2,SelectedColor2,0x00), 0.063),
            new GradientStop(Color.FromRgb(SubColor3,SelectedColor3,0x00), 0.937),
            new GradientStop(Color.FromRgb(SubColor4,SelectedColor4,0x00), 1.0)
        }), 90);
        private static Brush StopSelectedBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(SelectedColor1,SubColor1,0x00), 0.0),
            new GradientStop(Color.FromRgb(SelectedColor2,SubColor2,0x00), 0.063),
            new GradientStop(Color.FromRgb(SelectedColor3,SubColor3,0x00), 0.937),
            new GradientStop(Color.FromRgb(SelectedColor4,SubColor4,0x00), 1.0)
        }), 90);
        private static Brush CommentSelectedBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(0x00,0x00,SelectedColor1), 0.0),
            new GradientStop(Color.FromRgb(0x00,0x00,SelectedColor2), 0.063),
            new GradientStop(Color.FromRgb(0x00,0x00,SelectedColor3), 0.937),
            new GradientStop(Color.FromRgb(0x00,0x00,SelectedColor4), 1.0)
        }), 90);
        private static Brush RunSelectedBrush = new LinearGradientBrush(new GradientStopCollection(new List<GradientStop>()
        {
            new GradientStop(Color.FromRgb(SelectedColor1,0x00,SelectedColor1), 0.0),
            new GradientStop(Color.FromRgb(SelectedColor2,0x00,SelectedColor2), 0.063),
            new GradientStop(Color.FromRgb(SelectedColor3,0x00,SelectedColor3), 0.937),
            new GradientStop(Color.FromRgb(SelectedColor4,0x00,SelectedColor4), 1.0)
        }), 90);

        private static readonly Brush SelectedBorderBrush = new SolidColorBrush(Colors.White);
        private static readonly Brush NormalBorderBrush = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));

        // Современная плоская палитра карточек: тёмная основа, цветной акцент и бейдж типа.
        private static readonly Dictionary<NodeType, Brush> MainBrushes = new Dictionary<NodeType, Brush>()
        {
            { NodeType.Input, new SolidColorBrush(Color.FromRgb(0x23, 0x3A, 0x63)) },
            { NodeType.Optimization, new SolidColorBrush(Color.FromRgb(0x1B, 0x3B, 0x35)) },
            { NodeType.End, new SolidColorBrush(Color.FromRgb(0x4A, 0x2B, 0x20)) },
            { NodeType.Comment, new SolidColorBrush(Color.FromRgb(0x35, 0x2C, 0x55)) },
            { NodeType.Run, new SolidColorBrush(Color.FromRgb(0x45, 0x24, 0x47)) }
        };
        private static readonly Dictionary<NodeType, Brush> SelectedBrushes = new Dictionary<NodeType, Brush>()
        {
            { NodeType.Input, new SolidColorBrush(Color.FromRgb(0x2F, 0x4E, 0x86)) },
            { NodeType.Optimization, new SolidColorBrush(Color.FromRgb(0x25, 0x52, 0x47)) },
            { NodeType.End, new SolidColorBrush(Color.FromRgb(0x5E, 0x36, 0x28)) },
            { NodeType.Comment, new SolidColorBrush(Color.FromRgb(0x44, 0x38, 0x6E)) },
            { NodeType.Run, new SolidColorBrush(Color.FromRgb(0x5A, 0x2F, 0x5C)) }
        };
        private static readonly Dictionary<NodeType, Brush> AccentBrushes = new Dictionary<NodeType, Brush>()
        {
            { NodeType.Input, new SolidColorBrush(Color.FromRgb(0x60, 0xA5, 0xFA)) },
            { NodeType.Optimization, new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99)) },
            { NodeType.End, new SolidColorBrush(Color.FromRgb(0xFB, 0x92, 0x3C)) },
            { NodeType.Comment, new SolidColorBrush(Color.FromRgb(0xA7, 0x8B, 0xFA)) },
            { NodeType.Run, new SolidColorBrush(Color.FromRgb(0xF4, 0x72, 0xB6)) }
        };
        private static readonly Dictionary<NodeType, Brush> BadgeBrushes = new Dictionary<NodeType, Brush>()
        {
            { NodeType.Input, new SolidColorBrush(Color.FromRgb(0x3B, 0x82, 0xF6)) },
            { NodeType.Optimization, new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81)) },
            { NodeType.End, new SolidColorBrush(Color.FromRgb(0xEA, 0x58, 0x0C)) },
            { NodeType.Comment, new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6)) },
            { NodeType.Run, new SolidColorBrush(Color.FromRgb(0xEC, 0x48, 0x99)) }
        };
        private static readonly Dictionary<NodeType, string> TypeNames = new Dictionary<NodeType, string>()
        {
            { NodeType.Input, "INPUT" },
            { NodeType.Optimization, "РАСЧЁТ" },
            { NodeType.End, "ФИНИШ" },
            { NodeType.Comment, "КОММЕНТАРИЙ" },
            { NodeType.Run, "ЗАПУСК" }
        };
        #endregion

        #region Свойства
        /// <summary>
        /// Родительский узел. Может быть только один.
        /// </summary>
        public Node ParentNode
        {
            get => parent;
            set
            {
                if (parent != null)
                {
                    parent.ChildrenNodes.Remove(this);
                    ((NodePanel)Parent).Children.Remove(ParentLine);
                    parent.ChildrenLines.Remove(ParentLine);
                }
                parent = value;
                if (parent == null) ParentLine = null;
                else
                {
                    ParentLine = new Line()
                    {
                        Stroke = linebrush,
                        StrokeThickness = 2,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round
                    };
                    System.Windows.Controls.Panel.SetZIndex(ParentLine, 1);
                    ((Grid)this.Parent).Children.Add(ParentLine);
                    parent.ChildrenLines.Add(ParentLine);
                }

                parent?.ChildrenNodes.Add(this);

                if (DB != null)
                {
                    if (parent == null)
                        DB.Execute($"UPDATE `nodes` SET `parent`= 0 WHERE `id`={ID}");
                    else
                        DB.Execute($"UPDATE `nodes` SET `parent`= {parent.ID} WHERE `id`={ID}");
                }

                ParentChanged?.Invoke(this, new EventArgs());

                RePaint();
            }
        }

        /// <summary>
        /// Линия, соединяющая родителя и потомка
        /// </summary>
        public Line ParentLine;

        /// <summary>
        /// Список узлов-потомков
        /// </summary>
        public ObservableCollection<Node> ChildrenNodes
        {
            get => children;
            set
            {
                children = value;
                children.CollectionChanged -= ChildrenListChanged;
                children.CollectionChanged += ChildrenListChanged;
                ChildrenChanged?.Invoke(this, new EventArgs());
            }
        }

        /// <summary>
        /// Положение стыковки для родительского узла
        /// </summary>
        public Point ParentPosition {
            get
            {
                return GetPortPoint(ParentPort, true);
            }
        }

        /// <summary>
        /// Положение стыковки для узлов-потомков
        /// </summary>
        public Point ChildrenPosition
        {
            get
            {
                return GetPortPoint(ChildPort, false);
            }
        }

        /// <summary>
        /// Координаты центра порта относительно панели узлов.
        /// </summary>
        private Point GetPortPoint(FrameworkElement port, bool isInput)
        {
            if (port != null && port.ActualWidth > 0 && Parent is UIElement panel)
            {
                try
                {
                    return port.TranslatePoint(
                        new Point(port.ActualWidth / 2, port.ActualHeight / 2), panel);
                }
                catch { }
            }

            double x = isInput
                ? Margin.Left + (port?.ActualWidth ?? 22) / 2
                : Margin.Left + ActualWidth - (port?.ActualWidth ?? 22) / 2;
            double y = Margin.Top + (ActualHeight > 0 ? ActualHeight / 2 : 30);
            return new Point(x, y);
        }

        /// <summary>
        /// Должен ли у узла быть родитель
        /// </summary>
        public bool HasParent
        {
            get => hasparent;
            protected set
            {
                hasparent = value;
                ParentPort.Visibility = hasparent
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Должны ли у узла быть потомки
        /// </summary>
        public bool HasChildren
        {
            get => haschildren;
            protected set
            {
                haschildren = value;
                ChildPort.Visibility = haschildren
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        /// <summary>
        /// Заголовок узла.
        /// </summary>
        public string Title
        {
            get => NameText;
            set
            {
                NameText = value;
                NameLabel.Text = NameText ?? "";
            }
        }

        /// <summary>
        /// Подробная информация об узле
        /// </summary>
        public string Info
        {
            get => InfoText;
            set
            {
                InfoText = value;
                InfoBlock.Text = InfoText ?? "";
                InfoBlock.Visibility = string.IsNullOrEmpty(InfoText)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
        }

        /// <summary>
        /// Флаг перемещения узла
        /// </summary>
        public bool Drag { get; private set; }

        /// <summary>
        /// Тип узла. Может принимать значения «Ввод», «Оптимизация», «Параметрический» и «Комментарий»
        /// </summary>
        public NodeType Type
        {
            get => type;
            set
            {
                type = value;
                switch(type)
                {
                    case NodeType.Input:
                        SetNode(false, true, 10, 210);
                        ParentNode = null;
                        break;
                    case NodeType.Optimization:
                        SetNode(true, true, 3, 240);
                        break;
                    case NodeType.End:
                        SetNode(true, false, 3, 240);
                        foreach (Node N in ChildrenNodes.ToList())
                            N.ParentNode = null;
                        break;
                    case NodeType.Comment:
                        SetNode(true, false, 3, 230);
                        foreach (Node N in ChildrenNodes.ToList())
                            N.ParentNode = null;
                        break;
                    case NodeType.Run:
                        SetNode(true, true, 10, 230);
                        break;
                }

                FillRect.Background = selected ? SelectedBrushes[Type] : MainBrushes[Type];
                FillRect.BorderBrush = selected ? SelectedBorderBrush : NormalBorderBrush;
                AccentBar.Background = AccentBrushes[Type];
                TypeBadge.Background = BadgeBrushes[Type];
                TypeLabel.Text = TypeNames[Type];
            }
        }

        /// <summary>
        /// Номер узла в БД
        /// </summary>
        public long ID
        {
            get => id;
            private set
            {
                // Заменить номер можно только с нуля.
                if (id > 0) return;
                if (value <= 0) return;
                id = value;
            }
        }

        /// <summary>
        /// Ссылка на номер задания в БД, с которым ассоциирован узел
        /// </summary>
        public Job NodeJob
        {
            get => job;
            set
            {
                if (Type == NodeType.Optimization || Type == NodeType.End)
                {
                    if (value == null)
                    {
                        job = null;
                        return;
                    }
                    Type = value.Task == 1 ? NodeType.End : NodeType.Optimization;

                    job = value;
                    if (DB != null)
                        _ = DB.Execute($"UPDATE `nodes` SET `job`= {job.ID} WHERE `id`={ID}");

                    Title = job.Name;
                    Info = job.ToString();
                    RefreshLayoutDeferred();
                }
                else
                    job = null;
            }
        }

        /// <summary>
        /// Флаг выделения узла
        /// </summary>
        public bool Selected
        {
            get => selected;
            set
            {
                selected = value;
                FillRect.Background = selected ? SelectedBrushes[Type] : MainBrushes[Type];
                FillRect.BorderBrush = selected ? SelectedBorderBrush : NormalBorderBrush;
                FillRect.BorderThickness = selected ? new Thickness(2) : new Thickness(1);
            }
        }

        /// <summary>
        /// Событие, возникающее при изменении родителя
        /// </summary>
        public event EventHandler ParentChanged;

        /// <summary>
        /// Событие, возникающее при любом изменении списка потомков
        /// </summary>
        public event EventHandler ChildrenChanged;

        /// <summary>
        /// Многоядерный запуск программ. Только для типа Run
        /// </summary>
        public bool? ParallelRun
        {
            get => parallelrun;
            set
            {
                if (Type == NodeType.Run)
                {
                    parallelrun = value == null ? false : value;
                    int Par = parallelrun == true ? 1 : 0;
                    DB.Execute($"UPDATE `nodes` SET `job`={Par} WHERE `id`={ID};");
                }
                else
                    parallelrun = null;
            }
        }
        #endregion

        #region Конструкторы
        public Node()
        {
            InitializeComponent();
            System.Windows.Controls.Panel.SetZIndex(this, 2);
        }

        /// <summary>
        /// Загрузка одиночного узла из БД
        /// </summary>
        /// <param name="DB">База данных SQLite</param>
        /// <param name="ID">Номер узла</param>
        /// <returns></returns>
        public static Node LoadFromDB(SQLiteDataBase DB, long ID)
        {
            using (DataTable dt = DB.ReadTable($"SELECT * FROM `nodes` WHERE `id`={ID};"))
            {
                if (dt.Rows.Count == 0) return null;

                DataRow dr = dt.Rows[0];

                NodeType NT = (NodeType)Enum.ToObject(typeof(NodeType), dr.Field<long>("type"));
                string name = dr.Field<string>("name");

                Node NN = new Node()
                {
                    DB = DB,
                    ID = ID,
                    Type = NT,
                    Title = name,
                    Info = dr.Field<string>("comment"), 
                    Margin = new Thickness(dr.Field<double>("pos_x"), dr.Field<double>("pos_y"), 0, 0)
                };

                return NN;
            }
        }
        #endregion

        #region Методы

        /// <summary>
        /// Перерисовка узла
        /// </summary>
        public void RePaint()
        {
            if (ParentNode != null && ParentLine != null)
            {
                Point ParentPoint = ParentNode.ChildrenPosition;
                Point MyPoint = ParentPosition;
                ParentLine.X1 = ParentPoint.X;
                ParentLine.Y1 = ParentPoint.Y;
                ParentLine.X2 = MyPoint.X;
                ParentLine.Y2 = MyPoint.Y;
            }

            Point MyChildrenPoint = ChildrenPosition;
            for (int i = 0; i < ChildrenNodes.Count && i < ChildrenLines.Count; i++)
            {
                Point ChildrenPoint = ChildrenNodes[i].ParentPosition;
                ChildrenLines[i].X1 = MyChildrenPoint.X;
                ChildrenLines[i].Y1 = MyChildrenPoint.Y;
                ChildrenLines[i].X2 = ChildrenPoint.X;
                ChildrenLines[i].Y2 = ChildrenPoint.Y;
            }
        }

        /// <summary>
        /// Прекращение перетаскивания объекта
        /// </summary>
        public void StopDrag()
        {
            if (ID == 0) Save();
            else DB.Execute($"UPDATE `nodes` SET `pos_x`={FormatDouble(Margin.Left)}, `pos_y`={FormatDouble(Margin.Top)} WHERE `id`={ID}");
            Drag = false;
        }

        /// <summary>
        /// Получить смещение мыши относительно старого положения
        /// </summary>
        /// <param name="Position"></param>
        /// <returns></returns>
        public Point MoveDelta(Point Position)
        {
            Point MD = new Point(Position.X - StartDrag.X, Position.Y - StartDrag.Y);
            StartDrag = Position;
            return MD;
        }

        /// <summary> 
        /// Перемещение узла
        /// </summary>
        /// <param name="CurrentPosition">Текущее положение курсора</param>
        public void MoveTo(Point CurrentPosition)
        {
            Point Delta = MoveDelta(CurrentPosition);
            Move(Delta);
            RePaint();
        }

        /// <summary>
        /// Перемещение узла на вектор изменения Delta
        /// </summary>
        /// <param name="Delta">Вектор перемещения</param>
        public void Move(Point Delta)
        {
            if (Drag) Moving = true;
            
            double X = Margin.Left + Delta.X;
            if (X < 0) X = 0;
            double maxX = Math.Max(0, ((FrameworkElement)Parent).ActualWidth - ActualWidth);
            if (X > maxX) X = maxX;
            double Y = Margin.Top + Delta.Y;
            if (Y < 0) Y = 0;
            double maxY = Math.Max(0, ((FrameworkElement)Parent).ActualHeight - ActualHeight);
            if (Y > maxY) Y = maxY;
            Margin = new Thickness(X, Y, 0, 0);
            RePaint();
        }

        /// <summary>
        /// Принудительно пересчитывает разметку и линии связей.
        /// </summary>
        public void RefreshLayout()
        {
            UpdateLayout();
            RePaint();
            ParentNode?.RePaint();
        }

        /// <summary>
        /// Откладывает пересчёт разметки до завершения текущей операции,
        /// чтобы карточка сразу отображалась целиком, а не пустой.
        /// </summary>
        private void RefreshLayoutDeferred()
        {
            if (!IsLoaded) return;
            Dispatcher.BeginInvoke(new Action(RefreshLayout),
                System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private static string FormatDouble(double value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Сохранение узла в известной базе данных
        /// </summary>
        /// <returns></returns>
        public bool Save()
        {
            int NType = (int)Type;
            string SafeName = (NameText ?? "").Replace("'", "''");
            string Comment = (InfoText ?? "").Replace("'", "''");
            long JobID = Type == NodeType.Run
                ? (ParallelRun == true ? 1 : 0)
                : (NodeJob?.ID ?? 0);
            long Par = ParentNode == null ? 0 : ParentNode.ID;
            if (ID == 0)
            {
                bool OK = DB.Execute($"INSERT INTO `nodes` (`type`, `name`, `parent`, `comment`, `job`, `pos_x`, `pos_y`)" +
                    $"VALUES ({NType}, '{SafeName}', {Par}, '{Comment}', {JobID}, {FormatDouble(Margin.Left)}, {FormatDouble(Margin.Top)});");
                ID = DB.LastID;
                return OK;
            }

            return DB.Execute($"UPDATE `nodes` SET `type`={NType}, `name`='{SafeName}', `parent`={Par}, " +
                $"`comment`='{Comment}', `job`={JobID}, `pos_x`={FormatDouble(Margin.Left)}, `pos_y`={FormatDouble(Margin.Top)} WHERE `id`={ID}");
        }

        /// <summary>
        /// Сохранение узла в базе данных
        /// </summary>
        /// <param name="db">База данных SQLite</param>
        /// <returns></returns>
        public bool Save(SQLiteDataBase db)
        {
            DB = db;
            return Save();
        }

        /// <summary>
        /// Загрузка потомков узла
        /// </summary>
        public void LoadChildren()
        {
            using (DataTable dt = DB.ReadTable($"SELECT * FROM `nodes` WHERE `parent`={ID};"))
            {
                foreach (DataRow dr in dt.Rows)
                {
                    Node NN = new Node()
                    {
                        DB = DB,
                        ID = dr.Field<long>("id"),
                        Type = (NodeType)dr.Field<long>("type"),
                        Title = dr.Field<string>("name"),
                        Info = dr.Field<string>("comment"),
                        Margin = new Thickness(dr.Field<double>("pos_x"), dr.Field<double>("pos_y"), 0, 0)
                    };

                    switch (NN.Type)
                    {
                        case NodeType.Optimization:
                        case NodeType.End:
                            NN.NodeJob = Job.Load(DB, dr.Field<long>("job"));
                            break;
                        case NodeType.Run:
                            NN.ParallelRun = dr.Field<long>("job") == 1;
                            break;
                    }


                    ((NodePanel)Parent).Children.Add(NN);
                    NN.ParentNode = this;
                    NN.LoadChildren();
                }
            }
        }


        /// <summary>
        /// Настройка ноды под тип
        /// </summary>
        /// <param name="hasParent">Наличие родителя</param>
        /// <param name="hasChildren">Наличие потомка</param>
        /// <param name="Radius">Радиус скругления</param>
        /// <param name="fill">Заливка</param>
        /// <param name="width">Ширина</param>
        private void SetNode(bool hasParent, bool hasChildren, double Radius, double width)
        {
            HasParent = hasParent;
            HasChildren = hasChildren;
            FillRect.CornerRadius = new CornerRadius(10);
            Width = width;
        }

        /// <summary>
        /// Удаляет все ссылки и запись в БД
        /// </summary>
        public void Delete()
        {
            ParentNode = null;
            foreach (Node N in ChildrenNodes.ToArray())
                N.ParentNode = null;
            DB.Execute($"DELETE FROM `nodes` WHERE `id`={ID}");
            if (NodeJob != null)
                DB.Execute($"DELETE FROM `jobs` WHERE `id`={NodeJob.ID}");
        }

        /// <summary>
        /// Обработка входящего сигнала
        /// </summary>
        /// <param name="sygnal"></param>
        /// <returns></returns>
        public Sygnal SendSygnal(Sygnal sygnal = null)
        {
            if (sygnal == null) Console.WriteLine("Создание нового сигнала");
            Sygnal CurrentSygnal = sygnal == null ? new Sygnal(this) : sygnal;
            if (Type == NodeType.Run)
            {
                Console.WriteLine("Создание нового сигнала узлом запуска");
                Sygnal NewSygnal = new Sygnal(ParentNode, Title) { Parallel = ParallelRun == true, ParentParallel = CurrentSygnal.Parallel };
                foreach (Node N in ChildrenNodes.Where(x => x.Type != NodeType.Comment))
                    NewSygnal = N.SendSygnal(NewSygnal);
                ((NodePanel)Parent).Sygnals.Insert(0, NewSygnal);

                CurrentSygnal.Children.Add(NewSygnal);
                NewSygnal.ParentSygnal = CurrentSygnal;
                return CurrentSygnal;
            }

            if (NodeJob != null)
            {
                if (Type != NodeType.Input)
                    Console.WriteLine($"Добавление задания {NodeJob.Name} в список");
                CurrentSygnal.Jobs.Add(NodeJob);
            }
            foreach (Node N in ChildrenNodes.Where(x => x.Type != NodeType.Comment))
                CurrentSygnal = N.SendSygnal(CurrentSygnal);
            return CurrentSygnal;
        }

        /// <summary>
        /// Запуск сигнала из INPUT узла
        /// </summary>
        /// <returns></returns>
        public Sygnal StartSygnal()
        {
            if (Type != NodeType.Input) return null;
            return SendSygnal();
        }

        /// <summary>
        /// Удаление узла и всех его потомков
        /// </summary>
        public void DeleteAll()
        {
            foreach (Node N in ChildrenNodes.ToArray())
                N.DeleteAll();

            Delete();
        }

        /// <summary>
        /// Добавление данного узла в качестве потомка
        /// </summary>
        private void ConnectChildren()
        {
            NodePanel NP = (NodePanel)Parent;

            if (NP.ConnectionChild == this) NP.ConnectionChild = null;

            if (NP.ConnectionParent != null)
            {
                ParentNode = NP.ConnectionParent;
                NP.ConnectionParent = null;
            }
        }

        /// <summary>
        /// Добавление данного узла в качестве hjlbntkz
        /// </summary>
        private void ConnectParent()
        {
            NodePanel NP = (NodePanel)Parent;

            if (NP.ConnectionParent == this) NP.ConnectionParent = null;

            if (NP.ConnectionChild != null)
            {
                NP.ConnectionChild.ParentNode = this;
                NP.ConnectionChild = null;
            }
        }

        /// <summary>
        /// Дублирование узла. Задача, связанная с узлом также дублируется.
        /// </summary>
        /// <returns></returns>
        public Node Dublicate()
        {
            Node NewNode = new Node()
            {
                DB = DB,
                Type = Type,
                Title = Title,
                Info = Info,
                Margin = new Thickness(Margin.Left, Margin.Top + (ActualHeight > 0 ? ActualHeight : 80) + 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment,
                VerticalAlignment = VerticalAlignment
            };

            if (NodeJob != null)
                NewNode.NodeJob = NodeJob.Dublicate();
            if (Type == NodeType.Run)
                NewNode.ParallelRun = ParallelRun;
            NewNode.Save();

            return NewNode;
        }
        #endregion

        #region События
        private void ChildrenRect_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ((NodePanel)Parent).ConnectionParent = this;
        }

        private void ChildrenRect_MouseUp(object sender, MouseButtonEventArgs e)
        {
            ConnectParent();
        }

        private void ParentRect_MouseUp(object sender, MouseButtonEventArgs e)
        {
            ConnectChildren();
        }

        private void ParentRect_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ((NodePanel)Parent).ConnectionChild = this;
        }

        private void Rectangle_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {

        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshLayout();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (IsLoaded)
            {
                RePaint();
                ParentNode?.RePaint();
            }
        }

        /// <summary>
        /// Событие. Изменение списка потомков
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ChildrenListChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            ChildrenChanged?.Invoke(this, new EventArgs());
        }
        
        /// <summary>
        /// Событие. Кнопка нажата
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Rectangle_MouseDown(object sender, MouseButtonEventArgs e)
        {
            StartDrag = e.GetPosition((IInputElement)Parent);
            if (e.ChangedButton == MouseButton.Left)
            {
                if (e.ClickCount == 2)
                {
                    switch (Type)
                    {
                        case NodeType.Run:
                            RunData runData = RunWindow.EditRun(new RunData() { Parallel = ParallelRun == true, Text = Title });
                            if (runData.OK)
                            {
                                ParallelRun = runData.Parallel;
                                Title = runData.Text;
                            }
                            break;
                        case NodeType.Optimization:
                        case NodeType.End:
                            Job newJob = JobEdit.Edit((SQLiteConfig)DB, NodeJob);
                            if (newJob != null) NodeJob = newJob;
                            RePaint();
                            break;
                        case NodeType.Comment:
                            KeyValuePair<string, string> Data = AddParam.Edit("Редактирование комментария", new KeyValuePair<string, string>(Title, Info), "Заголовок", "Содержание");
                            if (Data.Key == null) break;
                            Title = Data.Key;
                            Info = Data.Value;
                            break;
                    }
                    return;
                }

                Drag = true;
                Moving = false;
                SingleSelection = false;

                if (System.Windows.Forms.Control.ModifierKeys == Keys.Control)
                {
                    if (!Selected)
                    {
                        Selected = true;
                        Drag = false;
                    }
                    else
                        SingleSelection = true;
                }

                else
                {

                    if (!Selected)
                    {
                        ((NodePanel)Parent).DeselectAll();
                        Selected = true;
                    }
                    else
                        SingleSelection = true;
                }
            }
        }

        /// <summary>
        /// Событие. Кнопка отпущена
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Rectangle_MouseUp(object sender, MouseButtonEventArgs e)
        {
            NodePanel NP = (NodePanel)Parent;

            if (NP.ConnectionChild != null || NP.ConnectionParent != null)
            {
                if (NP.ConnectionChild == null)
                {
                    ConnectChildren();
                    e.Handled = true;
                    return;
                }
                if (NP.ConnectionParent == null)
                {
                    ConnectParent();
                    e.Handled = true;
                    return;
                }
            }

            if (e.ChangedButton == MouseButton.Left)
                if (SingleSelection && !Moving)
                    Selected = false;

            NP.SaveSelected();

            e.Handled = true;
        }

        /// <summary>
        /// Событие. Движение мыши
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Rectangle_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {

        }

        private void Grid_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
        {
            NodePanel NP = (NodePanel)Parent;
            NP.MouseOn = this;
        }

        private void Grid_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            NodePanel NP = (NodePanel)Parent;
            NP.MouseOn = null;
        }
        #endregion

    }

    /// <summary>
    /// Определяет тип узла.
    /// </summary>
    public enum NodeType { Input, Optimization, End, Comment, Run }
}
