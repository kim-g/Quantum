using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Quantum
{
    /// <summary>
    /// Экспортирует визуальное дерево диаграммы энергий в векторный формат SVG.
    /// Поддерживает прямоугольники, линии, полигоны, текст и растровые изображения
    /// (встраиваются в SVG в base64).
    /// </summary>
    public static class DiagramSvgExporter
    {
        public static string Export(FrameworkElement root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            root.UpdateLayout();

            double width = root.ActualWidth > 0 ? root.ActualWidth : 800;
            double height = root.ActualHeight > 0 ? root.ActualHeight : 500;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"no\"?>");
            sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"{F(width)}\" height=\"{F(height)}\" viewBox=\"0 0 {F(width)} {F(height)}\">");

            string background = "#FFFFFF";
            Panel rootPanel = root as Panel;
            if (rootPanel != null && rootPanel.Background is SolidColorBrush panelBrush)
                background = ColorToSvg(panelBrush.Color);
            else if (root is Control rootControl && rootControl.Background is SolidColorBrush controlBrush)
                background = ColorToSvg(controlBrush.Color);
            sb.AppendLine($"  <rect x=\"0\" y=\"0\" width=\"{F(width)}\" height=\"{F(height)}\" fill=\"{background}\"/>");

            AppendChildren(root, root, sb);

            sb.AppendLine("</svg>");
            return sb.ToString();
        }

        private static void AppendChildren(Visual parent, Visual root, StringBuilder sb)
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                Visual child = VisualTreeHelper.GetChild(parent, i) as Visual;
                if (child == null) continue;
                AppendVisual(child, root, sb);
            }
        }

        private static void AppendVisual(Visual visual, Visual root, StringBuilder sb)
        {
            UIElement element = visual as UIElement;
            if (element != null && !element.IsVisible) return;

            // Выделение не должно попадать в экспортируемое изображение.
            FrameworkElement frameworkElement = visual as FrameworkElement;
            if (frameworkElement != null && frameworkElement.Name == "SelectedRect") return;

            TextBlock textBlock = visual as TextBlock;
            if (textBlock != null)
            {
                AppendText(textBlock, root, sb);
                return;
            }

            Image image = visual as Image;
            if (image != null)
            {
                AppendImage(image, root, sb);
                return;
            }

            Rectangle rectangle = visual as Rectangle;
            if (rectangle != null)
            {
                AppendRectangle(rectangle, root, sb);
                return;
            }

            Line line = visual as Line;
            if (line != null)
            {
                AppendLine(line, root, sb);
                return;
            }

            Polygon polygon = visual as Polygon;
            if (polygon != null)
            {
                AppendPolygon(polygon, root, sb);
                return;
            }

            AppendChildren(visual, root, sb);
        }

        private static Rect BoundsOf(FrameworkElement element, Visual root)
        {
            GeneralTransform transform = element.TransformToAncestor(root);
            return transform.TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        }

        private static void AppendRectangle(Rectangle rectangle, Visual root, StringBuilder sb)
        {
            Rect bounds = BoundsOf(rectangle, root);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            sb.Append($"  <rect x=\"{F(bounds.X)}\" y=\"{F(bounds.Y)}\" width=\"{F(bounds.Width)}\" height=\"{F(bounds.Height)}\"");
            if (rectangle.RadiusX > 0 || rectangle.RadiusY > 0)
                sb.Append($" rx=\"{F(rectangle.RadiusX)}\" ry=\"{F(rectangle.RadiusY)}\"");

            SolidColorBrush fill = rectangle.Fill as SolidColorBrush;
            sb.Append($" fill=\"{BrushColor(rectangle.Fill)}\"");
            if (fill != null && fill.Color.A < 255)
                sb.Append($" fill-opacity=\"{F(fill.Color.A / 255.0)}\"");
            if (rectangle.Opacity < 1)
                sb.Append($" opacity=\"{F(rectangle.Opacity)}\"");

            SolidColorBrush stroke = rectangle.Stroke as SolidColorBrush;
            if (stroke != null && stroke.Color.A > 0)
            {
                sb.Append($" stroke=\"{ColorToSvg(stroke.Color)}\" stroke-width=\"{F(rectangle.StrokeThickness)}\"");
                if (stroke.Color.A < 255)
                    sb.Append($" stroke-opacity=\"{F(stroke.Color.A / 255.0)}\"");
            }
            sb.AppendLine("/>");
        }

        private static void AppendLine(Line line, Visual root, StringBuilder sb)
        {
            GeneralTransform transform = line.TransformToAncestor(root);
            Point p1 = transform.Transform(new Point(line.X1, line.Y1));
            Point p2 = transform.Transform(new Point(line.X2, line.Y2));
            SolidColorBrush stroke = line.Stroke as SolidColorBrush;
            if (stroke == null || stroke.Color.A == 0) return;

            sb.AppendLine($"  <line x1=\"{F(p1.X)}\" y1=\"{F(p1.Y)}\" x2=\"{F(p2.X)}\" y2=\"{F(p2.Y)}\" stroke=\"{ColorToSvg(stroke.Color)}\" stroke-width=\"{F(line.StrokeThickness)}\" stroke-linecap=\"round\"/>");
        }

        private static void AppendPolygon(Polygon polygon, Visual root, StringBuilder sb)
        {
            if (polygon.Points == null || polygon.Points.Count == 0) return;
            GeneralTransform transform = polygon.TransformToAncestor(root);
            StringBuilder points = new StringBuilder();
            foreach (Point point in polygon.Points)
            {
                Point p = transform.Transform(point);
                if (points.Length > 0) points.Append(' ');
                points.Append(F(p.X)).Append(',').Append(F(p.Y));
            }

            sb.Append($"  <polygon points=\"{points}\" fill=\"{BrushColor(polygon.Fill)}\"");
            SolidColorBrush stroke = polygon.Stroke as SolidColorBrush;
            if (stroke != null && stroke.Color.A > 0)
                sb.Append($" stroke=\"{ColorToSvg(stroke.Color)}\" stroke-width=\"{F(polygon.StrokeThickness)}\"");
            sb.AppendLine("/>");
        }

        private static void AppendText(TextBlock textBlock, Visual root, StringBuilder sb)
        {
            if (string.IsNullOrEmpty(textBlock.Text)) return;
            if (textBlock.Foreground == null) return;
            Rect bounds = BoundsOf(textBlock, root);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            Typeface typeface = new Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch);
            FormattedText formatted = new FormattedText(
                textBlock.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                typeface, textBlock.FontSize, Brushes.Black, 1.0);
            double baseline = bounds.Top + formatted.Baseline;

            string weight = textBlock.FontWeight.ToOpenTypeWeight() >= 600 ? "bold" : "normal";
            string color = BrushColor(textBlock.Foreground);
            sb.AppendLine($"  <text x=\"{F(bounds.Left)}\" y=\"{F(baseline)}\" font-family=\"Segoe UI, Arial, sans-serif\" font-size=\"{F(textBlock.FontSize)}\" font-weight=\"{weight}\" fill=\"{color}\">{SecurityElement.Escape(textBlock.Text)}</text>");
        }

        private static void AppendImage(Image image, Visual root, StringBuilder sb)
        {
            BitmapSource bitmap = image.Source as BitmapSource;
            if (bitmap == null || bitmap.PixelWidth == 0 || bitmap.PixelHeight == 0) return;
            Rect bounds = BoundsOf(image, root);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string base64;
            using (MemoryStream stream = new MemoryStream())
            {
                encoder.Save(stream);
                base64 = Convert.ToBase64String(stream.ToArray());
            }

            sb.AppendLine($"  <image x=\"{F(bounds.X)}\" y=\"{F(bounds.Y)}\" width=\"{F(bounds.Width)}\" height=\"{F(bounds.Height)}\" preserveAspectRatio=\"xMidYMid meet\" xlink:href=\"data:image/png;base64,{base64}\"/>");
        }

        private static string BrushColor(Brush brush)
        {
            SolidColorBrush solid = brush as SolidColorBrush;
            if (solid == null) return "none";
            return ColorToSvg(solid.Color);
        }

        private static string ColorToSvg(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }

        private static string F(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
