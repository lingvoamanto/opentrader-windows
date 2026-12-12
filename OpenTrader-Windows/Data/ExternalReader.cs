using System;
using System.Collections.Generic;
using System.Reflection;

namespace OpenTrader.Data
{
    public class ExternalReaderObject
    {
        public string Name { get; set; }
        private object externalreader;
        public bool CanReadCurrent;
        public bool CanReadHistorical;
        public bool CanReadMany;

        public ExternalReaderObject(object externalreader, string name, bool canreadcurrent, bool canreadhistorical, bool canreadmany)
        {
            this.externalreader = externalreader;
            this.Name = name;
            this.CanReadHistorical = canreadhistorical;
            this.CanReadCurrent = canreadcurrent;
            this.CanReadMany = canreadmany;
        }

        public void ReadHistorical(DataFile datafile)
        {
            try
            {
                Type type = externalreader.GetType();
                type.GetMethod("ReadHistorical").Invoke(externalreader, new object[] { (object)datafile });
            }
            catch
            {

            }
        }

        public void ReadCurrent(DataFile datafile)
        {
            try
            {
                Type type = externalreader.GetType();
                type.GetMethod("ReadCurrent").Invoke(externalreader, new object[] { (object)datafile });
            }
            catch
            {

            }
        }

    }

    public class ExternalReaderList : List<ExternalReaderObject>
    {
        public ExternalReaderList()
        {
            Type[] types = Assembly.GetExecutingAssembly().GetTypes();
            foreach (Type type in types)
            {
                string typename = type.Name;
                if (type.BaseType != null)
                {
                    if (type.BaseType.Name == "ExternalReader" && typename != "ExternalReader")
                    {
                        object externalreader = Assembly.GetExecutingAssembly().CreateInstance(type.FullName);
                        System.Reflection.PropertyInfo nameproperty = type.GetProperty("Name");
                        string name = (string)nameproperty.GetValue(externalreader, null);
                        System.Reflection.PropertyInfo canreadcurrentproperty = type.GetProperty("CanReadCurrent");
                        bool canreadcurrent = (bool)canreadcurrentproperty.GetValue(externalreader, null);
                        System.Reflection.PropertyInfo canreadhistoricalproperty = type.GetProperty("CanReadHistorical");
                        bool canreadhistorical = (bool)canreadhistoricalproperty.GetValue(externalreader, null);
                        System.Reflection.PropertyInfo canreadmanyproperty = type.GetProperty("CanReadMany");
                        bool canreadmany = (bool)canreadmanyproperty.GetValue(externalreader, null);
                        this.Add(new ExternalReaderObject(externalreader, name, canreadcurrent, canreadhistorical, canreadmany));
                    }
                }
            }

            this.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.CurrentCulture));
        }
    }

    public class ExternalReader
    {
        virtual public string Name
        {
            get { return "External"; }
        }

        virtual public bool CanReadCurrent
        {
            get { return false; }
        }

        virtual public bool CanReadHistorical
        {
            get { return false; }
        }

        public ExternalReader()
        {
        }

        virtual public bool CanReadMany
        {
            get { return true; }
        }

        virtual public void ReadCurrent(DataFile datafile)
        {
        }

        virtual public void ReadHistorical(DataFile datafile)
        {
        }

        protected static void AddBar(DataFile datafile, DateTime date, double open, double high, double low, double close, double volume, bool replace)
        {
            Bars Bars = datafile.Bars;
            List<bool> interim = datafile.interim;
            List<int> barId = datafile.barId;

            // Every price we don't have in this list gets added
            if (Bars.Count == 0)
            {
                Bars.Add(date, open, high, low, close, volume);
                interim.Add(false);
                // int id = Bar.Save(datafile.YahooCode, date, open, high, low, close, volume, false);
                // barId.Add(id);
            }
            else if (Bars.Date[Bars.Count - 1] < date)
            {
                Bars.Add(date, open, high, low, close, volume);
                interim.Add(false);
                // int id = Bar.Save(datafile.YahooCode, date, open, high, low, close, volume, false);
                // barId.Add(id);
            }
            else if (Bars.Date[0] > date)
            {
                Bars.Insert(0, date, open, high, low, close, volume);
                interim.Insert(0, false);
                // int id = Bar.Save(datafile.YahooCode, date, open, high, low, close, volume, false);
                // barId.Insert(0, id);
            }
            else
            {
                bool found;
                int index = Bars.Find(date, out found);
                if (found)
                {
                    if (interim[index] || replace)
                    {
                        if (Math.Abs(volume) <= double.Epsilon) volume = Bars.Volume[index];
                        if (Math.Abs(low) <= double.Epsilon) low = Bars.Low[index];
                        if (Math.Abs(open) <= double.Epsilon) open = Bars.Open[index];
                        if (Math.Abs(close) <= double.Epsilon) close = Bars.Close[index];
                        if (Math.Abs(high) <= double.Epsilon) high = Bars.High[index];

                        Bars.Replace(index, date, open, high, low, close, volume);
                        interim[index] = false;
                        // int id = Bar.Save(datafile.YahooCode, date, open, high, low, close, volume, false);
                        // barId[index] = 0; 
                    }
                    else
                    {
                        if (Math.Abs(Bars.Volume[index]) <= double.Epsilon) Bars.Volume[index] = volume;
                        if (Math.Abs(Bars.Low[index]) <= double.Epsilon) Bars.Low[index] = low;
                        if (Math.Abs(Bars.Open[index]) <= double.Epsilon) Bars.Open[index] = open;
                        if (Math.Abs(Bars.Close[index]) <= double.Epsilon) Bars.Close[index] = close;
                        if (Math.Abs(Bars.High[index]) <= double.Epsilon) Bars.High[index] = high;
                        // int id = Bar.Save(datafile.YahooCode, date, Bars.Open[index], Bars.High[index], Bars.Low[index], Bars.Close[index], Bars.Volume[index], false);
                        // barId[index] = id;
                    }
                }
                else
                {
                    Bars.Insert(index, date, open, high, low, close, volume);
                    interim.Insert(index, false);
                    // int id = Bar.Save(datafile.YahooCode, date, open, high, low, close, volume, false);
                    // barId.Insert(index, id);
                }
            }
        }


    }
}

