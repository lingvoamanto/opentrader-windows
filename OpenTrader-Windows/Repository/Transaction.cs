using OpenTrader.Data;
using SoapHttpClient;
using SoapHttpClient.Enums;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Xml.Linq;

#if __IOS__
using Mono.Data.Sqlite;
using UIKit;
#endif
#if __MACOS__
using Mono.Data.Sqlite;
using AppKit;
#endif

namespace OpenTrader;

public class Transaction : IRepository<Transaction>
{
    public int Id { get; set; }
    public bool ShouldSync() => false;
    public void Remove(bool syncing = false) => Repository.Remove(this, tableName, syncing);
    public bool Save(bool syncing = false) => Save(this, tableName, tableColumns, syncing);
    public string FileName { get; set; }
    public string Method { get; set; }
    public string Data { get; set; }
    public bool Synced { get; set; }
    public int RecordId { get; set; }
    public string Machine { get; set; }
    public DateTime TimeStamp { get; set; }
    public Guid Guid { get; set; }

    static public List<Transaction> GetSynced(bool synced) => GetEquals(tableName, tableColumns, "Synced", false);

    #region database structure
    static string tableName = "transactions";
    public static string TableName { get { return tableName; } }

    static List<Repository.Column> tableColumns = new List<Repository.Column>() {
            new Repository.Column( "FileName", "table_name", "string", "(63)" ),
            new Repository.Column( "Method", "method", "string", "(31)" ),
            new Repository.Column( "Data", "data", "string", "" ),
            new Repository.Column( "Synced", "synced", "bool", "" ),
            new Repository.Column( "Machine", "machine", "string", "" ),
            new Repository.Column( "Guid", "guid", "guid", "" ),
            new Repository.Column( "TimeStamp", "timestamp", "DateTime", "" ),
            new Repository.Column( "RecordId", "table_id", "int", "" ),
    };

    public static List<Repository.Column> TableColumns { get { return tableColumns; } }
    #endregion database structure

    internal static List<Transaction> GetEquals(string tableName, List<Repository.Column> tableColumns, string field, bool value)
    {
        string fieldName = tableColumns.Find(c => c.Property == field).Name;
        List<Transaction> results = new List<Transaction>();
        var command = Repository.Connection.CreateCommand();
        string commandText = Repository.SelectCommand(tableName, tableColumns, true);
        command.CommandText = commandText + " WHERE " + fieldName + "=" + (value ? "1" : "0");
        var reader = command.ExecuteReader();

        while (reader.Read())
        {
            Transaction result = new Transaction();
            Repository.ReadValues(reader, TableColumns, result, true);
            results.Add(result);
        }
        return results;
    }


    public string Serialise() => "";

    public static void CreateTable() => Repository.CreateTable(tableName, tableColumns);

    public void Sync() { }
    

    public static void Add(string method, string tableName, int id, Guid guid, string json)
    {
        var machine = Preference.Get(Preference.Machine);
        Transaction transaction = new Transaction()
        {
            Method = method,
            FileName = tableName,
            Data = json,
            RecordId = id,
            Machine = machine.Value,
            TimeStamp = DateTime.Now,
            Guid = guid,
        };
        transaction.Save();
    }

    internal static bool Save(Transaction o, string tableName, List<Repository.Column> tableColumns, bool syncing = false)
    {
        int id = (int)o.GetType().GetProperty("Id").GetValue(o, null);
        Guid guid = (Guid)o.GetType().GetProperty("Guid").GetValue(o, null);
        bool inserted = false;
        var command = Repository.Connection.CreateCommand();
        command.CommandText = Repository.SelectCommand(tableName, tableColumns, true) + " WHERE id=" + id.ToString();
        var reader = command.ExecuteReader();

        if (reader.Read())
        {
            reader.Close();
            command = Repository.Connection.CreateCommand();
            command.CommandText = Repository.UpdateCommand(tableName, tableColumns);
            Repository.AddParameters(command, tableColumns, o, true);
            command.ExecuteNonQuery();
            if (o.ShouldSync())
            {
                string json = o.Serialise();
                Transaction.Add("update", tableName, id, guid, json);
            }
        }
        else
        {
            reader.Close();
            command = Repository.Connection.CreateCommand();
            command.CommandText = Repository.InsertCommand(tableName, tableColumns, o.Id != 0);
            Repository.AddParameters(command, tableColumns, o, o.Id != 0);
            command.ExecuteNonQuery();

            if (o.Id == 0)
            {
                command = Repository.Connection.CreateCommand();
                command.CommandText = "SELECT last_insert_rowid() AS ID";
                reader = command.ExecuteReader();
                if (reader.Read())
                {
                    id = (int)(long)reader["ID"];
                    o.GetType().GetProperty("Id").SetValue(o, id);
                    inserted = true;
                }
                reader.Close();
            }
            if (o.ShouldSync() && !syncing)
            {
                string json = o.Serialise();
                DebugHelper.WriteLine(json);
                Transaction.Add("insert", tableName, o.Id, o.Guid, json);
            }
        }

        return inserted;
    }


    public static async System.Threading.Tasks.Task SyncUp()
    {
        var machine = Preference.Get(Preference.Machine);
        var user = Preference.Get(Preference.OpenTraderUser);
        var password = Preference.Get(Preference.OpenTraderPassword);

        SoapClient.User = user.Value;
        SoapClient.Password = password.Value;
        SoapClient.Machine = machine.Value;

        List<Transaction> transactions = Transaction.GetSynced(false);
        foreach (Transaction transaction in transactions)
        {
            var results = await SoapClient.AddTransaction(transaction);
            if (!results.First().success)
                return;               // leave it queued and try again next time
            transaction.Remove();
        }
    }

    static bool isSyncing = false;
    static object lockObject = new object();

    public static async System.Threading.Tasks.Task SyncDown()
    {
        bool shouldReturn = false;
        lock(lockObject)
        {
            if (isSyncing)
                shouldReturn = true;
            isSyncing = true;
        }

        if (shouldReturn)
            return;


        var lastTransaction = Preference.Get(Preference.LastTransaction);
        var lastTimeStamp = Preference.Get(Preference.LastTimeStamp);
        var machine = Preference.Get(Preference.Machine);
        var user = Preference.Get(Preference.OpenTraderUser);
        var password = Preference.Get(Preference.OpenTraderPassword);

        SoapClient.User = user.Value;
        SoapClient.Password = password.Value;
        SoapClient.Machine = machine.Value;

        var transactions  = SoapClient.GetTransactionsFromTime(lastTimeStamp.Value, "2000");

        foreach (Transaction transaction in transactions)
        {
            if (transaction.Guid == Guid.Empty)
            {
                lastTimeStamp.Value = transaction.TimeStamp.ToString("yyyy-MM-dd HH:mm:ss.fff");
                lastTimeStamp.Save();
                continue;   // never process a record the cloud coudn't identify
            }

            try
            {
                switch(transaction.FileName)
                {
                    case OpenTrader.Data.DataSet.tableName:
                        {
                            var dataSet = new Data.DataSet().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                dataSet.Save(true);
                            else if (transaction.Method == "remove")
                                dataSet.Remove(true);
                        }
                        break;
                    case DataFile.tableName:
                        {
                            var dataFile = new DataFile().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                dataFile.Save(true);
                            else if (transaction.Method == "remove")
                                dataFile.Remove(true);
                        }
                        break;
                    case CandleData.tableName:
                        {
                            var candleData = new CandleData().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                candleData.Save(true);
                            else if (transaction.Method == "remove")
                                candleData.Remove(true);
                        }
                        break;
                    case JournalEntry.tableName:
                        {
                            var journalEntry = new JournalEntry().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                journalEntry.Save(true);
                            else if (transaction.Method == "remove")
                                journalEntry.Remove(true);
                        }
                        break;
                    case TrendLine.tableName:
                        {
                            var trendLine = new TrendLine().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                trendLine.Save(true);
                            else if (transaction.Method == "remove")
                                trendLine.Remove(true);
                        }
                        break;
                    case Dividend.tableName:
                        {
                            var dividend = new Dividend().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                dividend.Save(true);
                            else if (transaction.Method == "remove")
                                dividend.Remove(true);
                        }
                        break;
                    case Trade.tableName:
                        {
                            var trade = new Trade().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                trade.Save(true);
                            else if (transaction.Method == "remove")
                                trade.Remove(true);
                        }
                        break;
                    case OpenTrader.Data.Annotation.tableName:
                        {
                            var annotation = new Data.Annotation().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                annotation.Save(true);
                            else if (transaction.Method == "remove")
                                annotation.Remove(true);
                        }
                        break;
                    case ScriptFile.tableName:
                        {
                            var scriptFile = new ScriptFile().Deserialise(transaction.Data);
                            if (transaction.Method == "insert" || transaction.Method == "update")
                                scriptFile.Save(true);
                            else if (transaction.Method == "remove")
                                scriptFile.Remove(true);
                        }
                        break;
                    case "transaction":
                        {

                        }
                        break;
                    default:
                        break;
                }
            }
            catch(Exception debugException)
            {
                DebugHelper.Alert(debugException);
                return;
            }

            lastTimeStamp.Value = transaction.TimeStamp.ToString("yyyy-MM-dd HH:mm:ss.fff");
            lastTimeStamp.Save();
        }


        isSyncing = false;
    }

}
