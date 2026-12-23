using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Cyber
{
    /// <summary>Source text keys keep identity, game commands and save data independent of the chosen language.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    internal sealed partial class Language
    {
        static Language[] choices;
        static Language current;
        readonly Dictionary<string,string> entries=new(StringComparer.Ordinal);
        readonly string code;
        readonly Font font;
        readonly string name;
        internal static Font Font => current?.font;
        internal static string Name => current.name;
        internal static bool Multiple => choices.Length>1;
        internal static string Show(Phrase text) => text.Render(Lookup);

        static string Lookup(string source)
        {
            if (string.IsNullOrEmpty(source)) return "";
            if (current.entries.TryGetValue(source,out var translation)) return translation;
#if CYBER_SMOKE
            if (preview && source.Any(char.IsLetter)) return "["+source+"]";
#endif
            return source;
        }

        Language(string code,string table)
        {
            this.code=code;
            name=code;
            foreach (string row in table.Split('\n'))
            {
                var cells=row.TrimEnd('\r').Split('\t');
                if (cells.Length==1 && cells[0].Length==0) continue;
                if (cells.Length!=2) throw new FormatException(code+" / "+row);
                string key=cells[0], value=cells[1].Replace("\\n","\n");
                if (key=="@name") name=value;
                else if (key=="@font" && value.Length>0)
                {
                    font=Resources.Load<Font>(value);
                    if (!font) throw new FormatException("Missing font "+value);
                }
                else if (value.Length>0)
                {
                    if (!Phrase.Compatible(key,value)) throw new FormatException(code+" / "+key);
                    entries.Add(key.Replace("\\n","\n"),value);
                }
            }
        }

        internal static void Load()
        {
            var english=new Language("en","@name\tEnglish");
            var tables=new List<Language> {english};
            foreach (var file in Resources.LoadAll<TextAsset>("Locales").OrderBy(t=>t.name,StringComparer.Ordinal))
            {
                try
                {
                    if (tables.Any(t=>t.code==file.name)) throw new FormatException("Duplicate language "+file.name);
                    tables.Add(new Language(file.name,file.text));
                }
                catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
                {
                    Debug.LogWarning("Skipped language "+file.name+" / "+ex.Message);
                }
            }
            choices=tables.ToArray();
            string code=PlayerPrefs.GetString("language","en");
            current=choices.FirstOrDefault(c=>c.code==code)??english;
#if CYBER_SMOKE
            preview=false;
            if (Environment.GetEnvironmentVariable("CYBER_CAPTURE")!=null) current=english;
#endif
        }

        internal static void Next()
        {
            current=choices[(Array.IndexOf(choices,current)+1)%choices.Length];
            PlayerPrefs.SetString("language",current.code);
        }

#if CYBER_SMOKE
        static bool preview;

        /// <summary>Exercise the real reader and reorder substitutions without shipping a partial language.</summary>
        internal static void Preview(bool enable)
        {
            preview=enable;
            current=enable?new Language("test","RENEW\tRENOUVELER\n{0}/{1}\tPV {0}/{1}\nCourier\tMessager"):choices[0];
        }
#endif
    }
}
