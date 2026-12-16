using System.Data;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace BitRuisseau.Ui;

public class LibraryTable : TableView
{
    private readonly DataTable table = new DataTable();

    public LibraryTable()
    {
        X = 0;
        Y = 0;
        Width = Dim.Fill();
        Height = Dim.Fill();
        FullRowSelect = true;

        table.Columns.Add("Titre", typeof(string));
        table.Columns.Add("Artiste", typeof(string));
        table.Columns.Add("Année", typeof(string));
        table.Columns.Add("Durée", typeof(TimeSpan));
        table.Columns.Add("Taille", typeof(int));
        table.Columns.Add("Date d'ajout", typeof(DateTime));

        Table = new DataTableSource(table);
        Style.ColumnStyles[3] = new ColumnStyle { RepresentationGetter = value => FormatDuration((TimeSpan)value) };
        Style.ColumnStyles[4] = new ColumnStyle { RepresentationGetter = value => FormatSize((int)value) };
    }



    // durée en mm:ss
    private static string FormatDuration(TimeSpan duration)
    {
        return $"{(int)duration.TotalMinutes:00}:{duration.Seconds:00}";
    }

    // taille en Ko ou en Mo
    private static string FormatSize(int bytes)
    {
        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024} Ko";
        }

        return $"{bytes / (1024.0 * 1024.0):0.0} Mo";
    }

    public void AddRow(string title, string artist, string year, TimeSpan duration, int size, DateTime dateAdded)
    {
        table.Rows.Add(title, artist, year, duration, size, dateAdded);
        Update();
    }
    public void ClearRows()
    {
        table.Rows.Clear();
        Value = null;
        Update();
    }
}
