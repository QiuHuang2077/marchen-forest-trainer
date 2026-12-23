using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace MarchenTrainer
{
    internal class ItemInfo
    {
        public int Id;
        public string Name;
        public int StackLimit;
        public int QuantityLimit;
        public int Type;
        public string Icon;
        public string Description;
    }

    internal class StatusInfo
    {
        public int Id;
        public int MaxId;
        public string Name;
        public int Current;
        public int Max;
        public int Min;
        public bool IsPair;
    }

    internal class CurrencyInfo
    {
        public int Id;
        public string Name;
        public int Value;
    }

    internal class HelperClient : IDisposable
    {
        public const int Port = 48779;
        public const int HelperVersion = 15;
        TcpClient _client;
        StreamReader _reader;
        StreamWriter _writer;
        readonly object _lock = new object();
        public bool Connected { get { return _client != null && _client.Connected; } }

        public bool Ping()
        {
            try { return Send("PING").StartsWith("PONG"); } catch { return false; }
        }

        public bool Connect()
        {
            Disconnect();
            try
            {
                TcpClient c = new TcpClient();
                c.NoDelay = true;
                IAsyncResult ar = c.BeginConnect("127.0.0.1", Port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(700)) { c.Close(); return false; }
                c.EndConnect(ar);
                c.ReceiveTimeout = 5000;
                c.SendTimeout = 3000;
                NetworkStream ns = c.GetStream();
                _client = c;
                _reader = new StreamReader(ns, new UTF8Encoding(false));
                _writer = new StreamWriter(ns, new UTF8Encoding(false));
                _writer.AutoFlush = true;
                string pong = Send("PING");
                return pong.StartsWith("PONG\t" + HelperVersion + "\t");
            }
            catch { Disconnect(); return false; }
        }

        public void Disconnect()
        {
            try { if (_client != null) _client.Close(); } catch { }
            _client = null; _reader = null; _writer = null;
        }

        public void Dispose() { Disconnect(); }

        public string Send(string line)
        {
            lock (_lock)
            {
                if (_client == null) throw new InvalidOperationException(L.Get("client.not_connected"));
                _writer.Write(line + "\n");
                string first = _reader.ReadLine();
                if (first == null) { Disconnect(); throw new IOException(L.Get("client.disconnected")); }
                if (first == "CATALOG_BEGIN" || first == "STATUSES_BEGIN" || first == "CURRENCIES_BEGIN")
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(first);
                    while (true)
                    {
                        string l = _reader.ReadLine();
                        if (l == null) { Disconnect(); break; }
                        sb.AppendLine(l);
                        if (l == "CATALOG_END" || l == "STATUSES_END" || l == "CURRENCIES_END") break;
                    }
                    return sb.ToString();
                }
                return first;
            }
        }

        public List<ItemInfo> GetCatalog()
        {
            List<ItemInfo> list = new List<ItemInfo>();
            string resp = Send("CATALOG");
            string[] lines = resp.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string l in lines)
            {
                if (!l.StartsWith("ITEM\t")) continue;
                string[] p = l.Split('\t');
                if (p.Length < 5) continue;
                ItemInfo it = new ItemInfo();
                it.Id = int.Parse(p[1]);
                it.Name = p[2];
                it.StackLimit = int.Parse(p[3]);
                it.QuantityLimit = int.Parse(p[4]);
                if (p.Length > 5) int.TryParse(p[5], out it.Type);
                if (p.Length > 6) it.Icon = p[6];
                if (p.Length > 7) it.Description = p[7];
                list.Add(it);
            }
            return list;
        }

        public List<StatusInfo> GetStatuses()
        {
            List<StatusInfo> list = new List<StatusInfo>();
            string resp = Send("STATUSES");
            string[] lines = resp.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string l in lines)
            {
                if (!l.StartsWith("STATUS\t")) continue;
                string[] p = l.Split('\t');
                if (p.Length < 8) continue;
                StatusInfo s = new StatusInfo();
                s.Id = int.Parse(p[1]);
                s.MaxId = int.Parse(p[2]);
                s.Name = p[3];
                s.Current = int.Parse(p[4]);
                s.Max = int.Parse(p[5]);
                s.Min = int.Parse(p[6]);
                s.IsPair = p[7] == "PAIR";
                list.Add(s);
            }
            return list;
        }

        public List<CurrencyInfo> GetCurrencies()
        {
            List<CurrencyInfo> list = new List<CurrencyInfo>();
            string resp = Send("CURRENCIES");
            string[] lines = resp.Replace("\r", "").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string l in lines)
            {
                if (!l.StartsWith("CURRENCY\t")) continue;
                string[] p = l.Split('\t');
                if (p.Length < 4) continue;
                CurrencyInfo c = new CurrencyInfo();
                c.Id = int.Parse(p[1]);
                c.Name = p[2];
                c.Value = int.Parse(p[3]);
                list.Add(c);
            }
            return list;
        }

        static public byte[] ReadResource(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception(L.F("client.missing_resource", name));
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[81920];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                    return ms.ToArray();
                }
            }
        }
    }
}
