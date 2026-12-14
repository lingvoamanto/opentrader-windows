using Accord.Audio;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OpenTrader.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OpenTrader.Data
{
    public class Model : CloudObject<Model>, ICloudRepository<Model>
    {
        virtual public string Name { get; set; }
        public Language Language { get; set; }
        public string Json { get; set; }
        public DateTime Modified { get; set; }

        public const string  tableName = "scripts";
        public override string GetTableName() => tableName;
        public static string TableName { get { return tableName; } }

        static List<Repository.Column> tableColumns = new List<Repository.Column>() {
            new Repository.Column( "Guid", "guid", "guid", "" ),
            new Repository.Column( "Name", "name", "string", "" ), // Model Name
            new Repository.Column( "Modified", "modified", "UnixTime", "" ),
            new Repository.Column( "Json", "json", "string", "" ),
        };

        public void Remove(bool syncing = false) => Repository.Remove(this, tableName, syncing);

        public bool Save(bool syncing = false) => Save(tableName, tableColumns, syncing);

        override public string Serialise()
        {
            var sb = new System.Text.StringBuilder();
            StringWriter sw = new StringWriter(sb);

            using (JsonWriter writer = new JsonTextWriter(sw))
            {
                writer.Formatting = Formatting.Indented;

                writer.WriteStartObject();
                writer.WritePropertyName("Guid");
                writer.WriteValue(Guid.ToString());
                writer.WritePropertyName("Name");
                writer.WriteValue(Name.ToString());
                writer.WritePropertyName("Language");
                writer.WriteValue(Language);
                writer.WritePropertyName("Json");
                writer.WriteValue(Json);
                writer.WritePropertyName("Modified");
                writer.WriteValue((Modified - DateTime.UnixEpoch).TotalSeconds);
                writer.WriteEndObject();
            }
            return sb.ToString();
        }

        override public Model Deserialise(string data)
        {
            var jObject = JObject.Parse(data);

            Guid = jObject.FetchGuid("Guid");
            Name = jObject.FetchString("Name");
            Modified = jObject.FetchUnixTime("Modified");
            Json = jObject.FetchString("Json");
            Language = (Language)jObject.FetchInt("Language");

            return this;
        }


        public static void CreateTable() => Repository.CreateTable(tableName, tableColumns);
        public static void Configure()
        {
            CreateTable();
        }

        public static List<Model> GetAll()
        {
            var results = GetAll(tableName, tableColumns);
            results.Sort((a, b) => a.Name.CompareTo(b.Name));
            return results;
        }

    }
}
