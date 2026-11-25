using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SMZ.Conta.App.Printing;

public static class MonthlyFacsimilePrintService
{
    public static FixedDocument Build(MonthlyFacsimile model, Size? printableSize = null)
    {
        var size = printableSize ?? new Size(793.7, 1122.5);
        var left = Math.Max(24, 75.6 - (793.7 - size.Width) / 2);
        var top = Math.Max(20, (model.IsAssistenza ? 47.3 : 94.5) - (1122.5 - size.Height) / 2);
        var bottom = Math.Max(24, 75.6 - (1122.5 - size.Height) / 2);
        var bodyWidth = size.Width - left * 2;
        var tableWidth = model.IsAssistenza ? bodyWidth : Math.Min(bodyWidth + 57, size.Width - 70);
        var tableLeft = model.IsAssistenza ? left : left - 21;
        var document = new FixedDocument();
        document.DocumentPaginator.PageSize = size;
        StackPanel page = null!;
        var used = 0d;
        var available = 0d;
        void NewPage(bool first)
        {
            var fixedPage = new FixedPage { Width = size.Width, Height = size.Height, Background = Brushes.White };
            page = new StackPanel { Width = tableWidth };
            TextElement.SetFontFamily(page, new FontFamily("Calibri"));
            TextElement.SetForeground(page, Brushes.Black);
            FixedPage.SetLeft(page, tableLeft);
            var pageTop = first ? top : 60;
            FixedPage.SetTop(page, pageTop);
            fixedPage.Children.Add(page);
            var content = new PageContent();
            ((System.Windows.Markup.IAddChild)content).AddChild(fixedPage);
            document.Pages.Add(content);
            used = 0;
            available = size.Height - pageTop - bottom;
            if (first)
            {
                var intro = BuildIntroduction(model, bodyWidth);
                intro.Margin = new Thickness(left - tableLeft, 0, 0, 32);
                Add(intro);
            }
            Add(BuildRow(model, model.Headers, tableWidth, true));
        }
        void Add(FrameworkElement element)
        {
            element.Measure(new Size(tableWidth, double.PositiveInfinity));
            used += element.DesiredSize.Height;
            page.Children.Add(element);
        }

        var footer = BuildSignatures(bodyWidth);
        footer.Margin = new Thickness(left - tableLeft, 42, 0, 0);
        footer.Measure(new Size(tableWidth, double.PositiveInfinity));
        var footerHeight = footer.DesiredSize.Height;
        NewPage(true);
        for (var i = 0; i < model.Rows.Count; i++)
        {
            var row = BuildRow(model, model.Rows[i], tableWidth, false);
            row.Measure(new Size(tableWidth, double.PositiveInfinity));
            var reserve = i == model.Rows.Count - 1 ? footerHeight : 0;
            if (used + row.DesiredSize.Height + reserve > available)
                NewPage(false);
            if (used + row.DesiredSize.Height > available)
                throw new InvalidOperationException("Una riga del riepilogo supera la pagina A4. Ridurre le descrizioni prima della stampa.");
            Add(row);
        }
        // Preserve the five-line assistance form when the month contains fewer people.
        if (model.IsAssistenza)
            for (var i = model.Rows.Count; i < 5; i++)
            {
                var blank = BuildRow(model, ["", "", "", ""], tableWidth, false);
                blank.Measure(new Size(tableWidth, double.PositiveInfinity));
                if (used + blank.DesiredSize.Height + footerHeight > available) break;
                Add(blank);
            }
        Add(footer);
        foreach (var content in document.Pages)
        {
            var fixedPage = content.GetPageRoot(false);
            fixedPage.Measure(size);
            fixedPage.Arrange(new Rect(size));
            fixedPage.UpdateLayout();
        }
        return document;
    }

    private static StackPanel BuildIntroduction(MonthlyFacsimile model, double width)
    {
        var panel = new StackPanel { Width = width, HorizontalAlignment = HorizontalAlignment.Left };
        var logo = new BitmapImage();
        using (var source = new MemoryStream(model.Emblem))
        {
            logo.BeginInit(); logo.CacheOption = BitmapCacheOption.OnLoad; logo.StreamSource = source; logo.EndInit(); logo.Freeze();
        }
        panel.Children.Add(new Image { Source = logo, Width = 55, Height = 57, HorizontalAlignment = HorizontalAlignment.Center });
        panel.Children.Add(Text("POLIZIA DI STATO", 18.67, TextAlignment.Center, model.IsAssistenza));
        var centro = Text("Centro Nautico e Sommozzatori", 16, TextAlignment.Center);
        Typography.SetCapitals(centro, FontCapitals.SmallCaps);
        panel.Children.Add(centro);
        panel.Children.Add(Text("Nucleo Sommozzatori", 16, TextAlignment.Center));
        panel.Children.Add(Text("La Spezia", 16, TextAlignment.Center));
        var subject = new Grid { Margin = new Thickness(0, 52, 0, 0) };
        subject.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(model.IsAssistenza ? 94 : 84) });
        subject.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var subjectSize = model.IsAssistenza ? 18.67 : 17.33;
        var subjectLabel = Text("OGGETTO:", subjectSize, TextAlignment.Left);
        subjectLabel.TextWrapping = TextWrapping.NoWrap;
        subject.Children.Add(subjectLabel);
        var subjectBody = Text(model.Subject[(model.Subject.IndexOf(':') + 1)..].Trim(), subjectSize, TextAlignment.Justify);
        Grid.SetColumn(subjectBody, 1);
        subject.Children.Add(subjectBody);
        panel.Children.Add(subject);
        var circular = Text(model.Circular, 12, TextAlignment.Left);
        circular.Margin = new Thickness(0, 22, 0, 0);
        panel.Children.Add(circular);
        if (model.IsAssistenza)
        {
            var heading = Text("D I C H I A R A Z I O N E", 18.67, TextAlignment.Center, true);
            heading.Margin = new Thickness(0, 28, 0, 0);
            panel.Children.Add(heading);
        }
        var declaration = Text(model.Declaration, model.IsAssistenza ? 18.67 : 17.33, TextAlignment.Justify);
        declaration.Margin = new Thickness(0, model.IsAssistenza ? 28 : 44, 0, 0);
        if (model.IsAssistenza) declaration.LineHeight = 28;
        panel.Children.Add(declaration);
        return panel;
    }

    private static Grid BuildRow(MonthlyFacsimile model, string[] values, double width, bool header)
    {
        double[] proportions = model.IsAssistenza ? [3014, 3235, 1547, 1832] : [1217, 2357, 5544, 1373];
        var row = new Grid { Width = width, MinHeight = header ? 59 : model.IsAssistenza ? 21 : 29 };
        var total = proportions.Sum();
        for (var i = 0; i < values.Length; i++)
        {
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(width * proportions[i] / total) });
            var content = Text(values[i], model.IsAssistenza ? 14.67 : 16, header || i == 3 ? TextAlignment.Center : TextAlignment.Left, header);
            content.VerticalAlignment = VerticalAlignment.Center;
            var cell = new Border
            {
                BorderBrush = Brushes.Black, BorderThickness = new Thickness(.35),
                Padding = new Thickness(5, 2, 5, 2), Child = content,
            };
            Grid.SetColumn(cell, i);
            row.Children.Add(cell);
        }
        return row;
    }

    private static StackPanel BuildSignatures(double width)
    {
        var panel = new StackPanel { Width = width, HorizontalAlignment = HorizontalAlignment.Left };
        panel.Children.Add(Text("La Spezia, _______________", 16, TextAlignment.Left));
        var responsible = Text("Il Responsabile Nucleo SMZ", 16, TextAlignment.Center);
        responsible.Width = width / 2;
        responsible.HorizontalAlignment = HorizontalAlignment.Right;
        responsible.Margin = new Thickness(0, 36, 0, 0);
        panel.Children.Add(responsible);
        var director = Text("Il DIRETTORE", 16, TextAlignment.Left);
        director.Margin = new Thickness(0, 28, 0, 0);
        panel.Children.Add(director);
        return panel;
    }

    private static TextBlock Text(string text, double size, TextAlignment alignment, bool bold = false) => new()
    {
        Text = text, FontFamily = new FontFamily("Calibri"), FontSize = size,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, TextAlignment = alignment,
        TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Black,
    };
}
