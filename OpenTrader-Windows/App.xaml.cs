using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace OpenTrader;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public App()
    {
        Transaction.CreateTable();
        Preference.CreateTable();
        Data.DataSet.CreateTable();
        DataFile.CreateTable();
        Bar.CreateTable();
        Trade.CreateTable();
        CandleData.CreateTable();
        ScriptFile.CreateTable();
        JournalEntry.CreateTable();
        TrendLine.CreateTable();
        Dividend.CreateTable();
        Data.Annotation.CreateTable();
    }
}
