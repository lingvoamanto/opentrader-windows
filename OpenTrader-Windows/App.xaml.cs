using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Velopack;

namespace OpenTrader;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    [STAThread]
    private static void Main(string[] args)
    {
        VelopackApp.Build().Run();   // must come before anything else

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }

    public App()
    {
        Transaction.CreateTable();
        Preference.CreateTable();
        Data.DataSet.Configure();
        DataFile.Configure();
        Bar.CreateTable();
        Trade.Configure();
        CandleData.Configure();
        ScriptFile.Configure();
        JournalEntry.Configure();
        TrendLine.CreateTable();
        Dividend.Configure();
        Data.Annotation.Configure();
    }
}
