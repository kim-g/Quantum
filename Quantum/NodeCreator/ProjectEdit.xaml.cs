using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Quantum
{
    /// <summary>
    /// Логика взаимодействия для ProjectEdit.xaml
    /// </summary>
    public partial class ProjectEdit : Window
    {
        private int NodeN = 1;
        private SQLiteDataBase DB;

        public ProjectEdit()
        {
            InitializeComponent();
        }

        public static void JustShow(SQLiteDataBase db)
        {
            ProjectEdit PE = new ProjectEdit() { DB = db };
            Node Input = Node.LoadFromDB(PE.DB, 1);
            PE.Panel.Children.Add(Input);
            Input.LoadChildren();
            PE.ShowDialog();
        }

        /// <summary>
        /// Редактирование проекта
        /// </summary>
        /// <param name="db"></param>
        /// <param name="ProjectID"></param>
        public static void Edit(SQLiteDataBase db, long ProjectID)
        {
            Project P = Project.Load(db, ProjectID);

            ProjectEdit PE = new ProjectEdit() { DB = db };
            PE.NameTB.Text = P.Title;
            PE.DescriptionTB.Text = P.Description;
            Node Input = Node.LoadFromDB(PE.DB, P.Input);
            if (Input != null)
            {
                PE.Panel.Children.Add(Input);
                Input.LoadChildren();
            }
            PE.ShowDialog();
            P.Title = PE.NameTB.Text;
            P.Description = PE.DescriptionTB.Text;
        }

        private void Node1_MouseUp(object sender, MouseButtonEventArgs e)
        {
            ((Node)sender).RePaint();
        }

        private void Window_ContentRendered(object sender, EventArgs e)
        {
            Panel.UpdateLayout();
            foreach (Node N in Panel.Nodes)
            {
                N.UpdateLayout();
                N.RePaint();
            }
        }

        private void RunInputBtn_Click(object sender, RoutedEventArgs e)
        {
            RunData RD = RunWindow.NewRun();
            if (RD.Text == null) return;
            Node NewNode = AddNode(NodeType.Run, RD.Text, "");
            NewNode.ParallelRun = RD.Parallel;
            NewNode.Save();
            NewNode.RefreshLayout();
        }

        private void AddOptBtn_Click(object sender, RoutedEventArgs e)
        {
            Job NewJob = JobEdit.New(this, DB);
            if (NewJob == null) return;

            string Title = string.IsNullOrWhiteSpace(NewJob.Name) ? $"Узел {NodeN++}" : NewJob.Name;
            AddNode(NodeType.Optimization, Title, NewJob.ToString(), NewJob);
        }

        private void AddCommentBtn_Click(object sender, RoutedEventArgs e)
        {
            KeyValuePair<string, string> Comment = AddParam.Add("Добавить комментарий", "Заголовок", "Содержание");
            if (Comment.Key == null) return;
            AddNode(NodeType.Comment, Comment.Key, Comment.Value);
        }

        private Node AddNode(NodeType Type, string Title, string Comment, Job job = null)
        {
            Node NewNode = new Node()
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, 0, 0),
                Title = Title,
                Info = Comment,
                Type = Type
            };

            NewNode.Save(DB);

            // Задание назначаем до окончательного сохранения, чтобы узел сразу содержал
            // всю информацию и корректно отображался как раскрытая карточка.
            if (job != null)
                NewNode.NodeJob = job;

            Panel.Children.Add(NewNode);
            NewNode.UpdateLayout();

            Point Position = FindFreePosition(NewNode);
            NewNode.Margin = new Thickness(Position.X, Position.Y, 0, 0);
            NewNode.Save(DB);

            Panel.UpdateLayout();
            NewNode.RefreshLayout();
            foreach (Node N in Panel.Nodes)
                N.RePaint();

            return NewNode;
        }

        /// <summary>
        /// Подбирает свободное место на рабочем поле для нового узла.
        /// </summary>
        private Point FindFreePosition(Node node)
        {
            double width = node.ActualWidth > 0 ? node.ActualWidth : Math.Max(node.Width, 220);
            double height = node.ActualHeight > 0 ? node.ActualHeight : 80;
            double panelWidth = Math.Max(Panel.ActualWidth, 900);
            double panelHeight = Math.Max(Panel.ActualHeight, 560);
            double gapX = 55;
            double gapY = 30;

            for (int row = 0; row < 12; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    double x = 36 + col * (width + gapX);
                    double y = 26 + row * (height + gapY);
                    if (x + width > panelWidth - 16) continue;
                    if (y + height > panelHeight - 12) continue;

                    bool overlap = Panel.Nodes.Any(n => n != node && RectsOverlap(
                        x, y, width, height,
                        n.Margin.Left, n.Margin.Top, Math.Max(n.ActualWidth, n.Width), Math.Max(n.ActualHeight, 56)));
                    if (!overlap)
                        return new Point(x, y);
                }
            }

            int count = Panel.Nodes.Count;
            return new Point(36 + (count % 5) * 34, 26 + (count % 8) * 28);
        }

        private static bool RectsOverlap(double x1, double y1, double w1, double h1,
            double x2, double y2, double w2, double h2)
        {
            const double pad = 8;
            return x1 < x2 + w2 + pad && x1 + w1 + pad > x2 &&
                   y1 < y2 + h2 + pad && y1 + h1 + pad > y2;
        }

        private void DuplicateSelected()
        {
            List<Node> ToDublicate = Panel.Selected;
            if (ToDublicate.Count == 0) return;

            foreach (Node N in ToDublicate)
            {
                if (N.Type == NodeType.Input) continue;
                Node NewNode = N.Dublicate();
                Panel.Children.Add(NewNode);
                NewNode.UpdateLayout();
                Point Position = FindFreePosition(NewNode);
                NewNode.Margin = new Thickness(Position.X, Position.Y, 0, 0);
                NewNode.Save();
                N.Selected = false;
                NewNode.Selected = true;
                NewNode.RefreshLayout();
            }

            Panel.UpdateLayout();
            foreach (Node N in Panel.Nodes)
                N.RePaint();
        }

        private void DeleteSelected()
        {
            if (Panel.Selected.Count == 0) return;
            if (MessageBox.Show("Вы уверены, что хотите удалить выделенные узлы?", "Удаление узлов",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                Panel.DeleteSelectedNotes();
                Panel.UpdateLayout();
                foreach (Node N in Panel.Nodes)
                    N.RePaint();
            }
        }

        private void DuplicateBtn_Click(object sender, RoutedEventArgs e)
        {
            DuplicateSelected();
        }

        private void DeleteNodesBtn_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelected();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            // Не перехватываем клавиши, пока пользователь редактирует название или описание.
            if (Keyboard.FocusedElement is TextBox) return;

            switch (e.Key)
            {
                case Key.Delete:
                    DeleteSelected();
                    break;
                case Key.D:
                    if (e.KeyboardDevice.Modifiers == ModifierKeys.Control)
                    {
                        DuplicateSelected();
                        e.Handled = true;
                    }
                    break;
            }
        }
    }
}
