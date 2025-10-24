using Accord.Audio;
using Newtonsoft.Json;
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

        static string tableName = "scripts";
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

        static Model Deserialise(string data)
        {
            var sr = new StringReader(data);
            var reader = new JsonTextReader(sr);
            var model = new Model();
            object? propertyName = "";

            while (reader.Read())
            {
                switch (reader.TokenType)
                {
                    case JsonToken.PropertyName:
                        propertyName = reader.Value;
                        break;
                    case JsonToken.String:
                        if (reader.Value != null && propertyName != null)
                        {
                            switch (propertyName)
                            {
                                case "Guid":
                                    model.Guid = new Guid((string)reader.Value);
                                    break;
                                case "Name":
                                    model.Name = (string)reader.Value;
                                    break;
                                case "Modified":
                                    model.Modified = DateTime.UnixEpoch.AddSeconds((double)reader.Value);
                                    break;
                                case "Json":
                                    model.Json = (string)reader.Value;
                                    break;
                                case "Language":
                                    model.Language = (Language)(int)reader.Value;
                                    break;
                            }
                        }
                        break;
                }
            }

            return model;
        }


        public static void CreateTable() => Repository.CreateTable(tableName, tableColumns);

        public static List<Model> GetAll()
        {
            var results = GetAll(tableName, tableColumns);
            results.Sort((a, b) => a.Name.CompareTo(b.Name));
            return results;
        }

    }
}
