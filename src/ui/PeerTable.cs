using System.Data;
using BitRuisseau.Lib;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace BitRuisseau.Ui;

public class PeerTable : TableView
{
    private readonly DataTable table = new DataTable();

    public PeerTable()
    {
        X = 0;
        Y = 5;
        Width = Dim.Fill();
        Height = Dim.Fill();
        FullRowSelect = true;

        table.Columns.Add("Nom", typeof(string));
        table.Columns.Add("Titres partagés", typeof(string));
        table.Columns.Add("Adresse IP", typeof(string));
        table.Columns.Add("Peer ID", typeof(string));

        Table = new DataTableSource(table);
    }

    public int SelectedRow
    {
        get { return Value?.SelectedCell.Y ?? 0; }
    }

    public void AddRow(PeerInfo peer)
    {
        string where = peer.IsThisComputer ? $"{peer.Ip} (cet ordinateur)" : peer.Ip;
        table.Rows.Add(peer.Name, $"{peer.Count} titre(s)", where, peer.Id);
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
