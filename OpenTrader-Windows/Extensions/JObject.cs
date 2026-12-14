using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Media.Imaging;

namespace OpenTrader
{
    public static partial class Extensions
    {
        static JToken? Fetch(JObject o, string name) =>
            o.TryGetValue(name, out var token) && token.Type != JTokenType.Null ? token : null;

        public static string FetchString(this JObject o, string name) =>
            Fetch(o, name)?.ToString() ?? "";

        public static Guid FetchGuid(this JObject o, string name) =>
            Guid.TryParse(o.FetchString(name), out var guid) ? guid : Guid.Empty;

        public static int FetchInt(this JObject o, string name) =>
            Fetch(o, name) is JToken token ? (int)token : 0;

        public static double FetchDouble(this JObject o, string name) =>
            Fetch(o, name) is JToken token ? (double)token : 0;

        public static DateTime FetchUnixTime(this JObject o, string name) =>
            DateTime.UnixEpoch.AddSeconds(o.FetchDouble(name));

        public static bool FetchBool(this JObject o, string name) =>
            Fetch(o, name) is JToken token && (bool)token;

        public static byte[]? FetchBytes(this JObject o, string name)
        {
            var text = Fetch(o, name)?.ToString();
            return string.IsNullOrEmpty(text) ? null : Convert.FromBase64String(text);
        }
    }
}