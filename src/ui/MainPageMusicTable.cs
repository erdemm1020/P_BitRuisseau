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
    }

    public void AddRow(string title, string artist, string year, TimeSpan duration, int size, DateTime dateAdded)
    {
        table.Rows.Add(title, artist, year, duration, size, dateAdded);
        Update();
    }
}