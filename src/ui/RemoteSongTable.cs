using System.Data;
using Music.V1;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace BitRuisseau.Ui;

public class RemoteSongTable : TableView
{
    private readonly DataTable table = new DataTable();

    public RemoteSongTable()
    {
        X = 0;
        Y = 5;
        Width = Dim.Fill();
        Height = Dim.Fill();
        FullRowSelect = true;

        table.Columns.Add("Titre", typeof(string));
        table.Columns.Add("Artiste", typeof(string));
        table.Columns.Add("Durée", typeof(string));
        table.Columns.Add("Taille", typeof(string));
        table.Columns.Add("État", typeof(string));

        Table = new DataTableSource(table);
    }

    public int SelectedRow
    {
        get { return Value?.SelectedCell.Y ?? 0; }
    }

    private static string FormatDuration(ulong seconds)
    {
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }

    private static string FormatSize(ulong bytes)
    {
        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024} Ko";
        }

        return $"{bytes / (1024.0 * 1024.0):0.0} Mo";
    }

    public void AddRow(Song song, bool alreadyHere)
    {
        string state = alreadyHere ? "Déjà dans ma médiathèque" : "À ajouter";
        table.Rows.Add(song.Title, song.Artist, FormatDuration(song.LengthSecs), FormatSize(song.SizeBytes), state);
        Update();
    }

    public void ClearRows()
    {
        table.Rows.Clear();
        Value = null;
        Update();
    }

    public void SelectRow(int row)
    {
        SetSelection(0, row, false, null);
    }
}
