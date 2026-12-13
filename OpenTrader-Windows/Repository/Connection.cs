using System;
using System.IO;
using System.Data.SQLite;

namespace OpenTrader;

public partial class Repository
{
    static private SQLiteConnection? dbConnection;
    private static string connectionString = "";
    private static string documentsPath = "";
    private static string appDataPath = "";
    private static string configFile = "";

    public Repository()
    {
        if (dbConnection == null)
        {
            documentsPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal);
            appDataPath = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            appDataPath += System.IO.Path.DirectorySeparatorChar + "Lucis" + System.IO.Path.DirectorySeparatorChar + "OpenTrader";
            configFile = appDataPath + System.IO.Path.DirectorySeparatorChar + "Config.db";
            connectionString = "Data Source=" + configFile + "; Version=3";

            DirectoryInfo ConfigDir = new DirectoryInfo(appDataPath);
            if (!ConfigDir.Exists)
                ConfigDir.Create();

            dbConnection = new SQLiteConnection(connectionString);

            dbConnection.Open();
        }
    }

    public static string DocumentsPath
    {
        get
        {
            string path = documentsPath + Path.DirectorySeparatorChar + "OpenTrader";
            System.IO.Directory.CreateDirectory(path);
            return path;
        }
    }

    static public SQLiteConnection Connection
    {
        get
        {
            if (dbConnection == null)
            {
                documentsPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal);
                appDataPath = System.Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                appDataPath += System.IO.Path.DirectorySeparatorChar + "Lucis" + System.IO.Path.DirectorySeparatorChar + "OpenTrader";
                configFile = appDataPath + System.IO.Path.DirectorySeparatorChar + "Config.db";
                connectionString = "Data Source=" + configFile + "; Version=3";

                DirectoryInfo ConfigDir = new DirectoryInfo(appDataPath);
                if (!ConfigDir.Exists)
                    ConfigDir.Create();

                dbConnection = new SQLiteConnection(connectionString);

                dbConnection.Open();
            }
            return dbConnection;
        }
    }
}
