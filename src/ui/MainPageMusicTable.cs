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
        table.Columns.Add("Durée", typeof(string));

        Table = new DataTableSource(table);
    }

    public void AddRow(string title, string artist, string duration)
    {
        table.Rows.Add(title, artist, duration);
        Update();
    }
}