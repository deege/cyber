using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cyber
{
    /// <summary>Keep a sentence and its arguments intact until rendering. The simulator uses the English form.</summary>
    internal readonly struct Phrase
    {
        readonly string source;
        readonly object[] arguments;
        internal bool Empty => string.IsNullOrEmpty(source);

        Phrase(string source,object[] arguments)
        {
            this.source=source;
            this.arguments=arguments;
        }

        /// <summary>Wrap static labels and authored text without changing identifiers or save data.</summary>
        public static implicit operator Phrase(string source) => new(source,null);
        internal static Phrase F(string source,params object[] arguments) => new(source,arguments);

        /// <summary>List members are individually translatable, including nested descriptions.</summary>
        internal static Phrase Join(string separator,System.Collections.Generic.IEnumerable<Phrase> values) =>
            new(separator,values.Cast<object>().ToArray());

        /// <summary>Translators may reorder fields but cannot drop, add or change their formats.</summary>
        internal static bool Compatible(string key,string value)
        {
            const string field=@"\{\d+(?::0+)?\}";
            string[] Fields(string line) => Regex.Matches(line,field).Cast<Match>().Select(m=>m.Value)
                .OrderBy(s=>s,StringComparer.Ordinal).ToArray();
            return !Regex.IsMatch(Regex.Replace(value,field,""),"[{}]") && Fields(key).SequenceEqual(Fields(value));
        }

        internal string Render(Func<string,string> translate=null)
        {
            if (arguments==null) return Empty ? "" : translate?.Invoke(source) ?? source;
            var values=new object[arguments.Length];
            for (int i=0;i<arguments.Length;i++)
            {
                var value=arguments[i];
                values[i]=value is Phrase p ? p.Render(translate) :
                    value is string s && translate!=null ? translate(s) : value;
            }
            if (!source.Contains("{")) return string.Join(source,values);
            return string.Format(CultureInfo.InvariantCulture,translate?.Invoke(source) ?? source,values);
        }
    }
}
