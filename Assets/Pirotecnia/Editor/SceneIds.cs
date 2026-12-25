using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// Unity numera al azar los objetos de una escena nueva: reconstruirla daría un diff entero aunque nada cambie.
    /// Acá se renumeran en el orden en que se los referencia desde la raíz y se ordenan por número.
    /// </summary>
    public static class SceneIds
    {
        static readonly Regex Header = new Regex(@"^--- !u!(\d+) &(-?\d+)( stripped)?$", RegexOptions.Multiline);
        static readonly Regex Reference = new Regex(@"\{fileID: (-?\d+)\}");
        const string SceneRoots = "1660057539";

        sealed class Doc
        {
            public string type, id, stripped, body;
            public long number;
        }

        public static void Normalize(string path)
        {
            var text = File.ReadAllText(path);
            var headers = Header.Matches(text).Cast<Match>().ToList();
            var docs = new List<Doc>();
            for (int i = 0; i < headers.Count; i++)
            {
                int from = headers[i].Index + headers[i].Length;
                int to = i + 1 < headers.Count ? headers[i + 1].Index : text.Length;
                docs.Add(new Doc
                {
                    type = headers[i].Groups[1].Value, id = headers[i].Groups[2].Value, stripped = headers[i].Groups[3].Value,
                    body = text.Substring(from, to - from)
                });
            }
            var byId = docs.ToDictionary(d => d.id);
            var queue = new Queue<Doc>();
            // Los ajustes de la escena y la lista de raíces tienen número fijo.
            foreach (var d in docs.Where(d => long.Parse(d.id) < 100 || d.type == SceneRoots)
                         .OrderBy(d => d.type == SceneRoots).ThenBy(d => int.Parse(d.type)))
            {
                d.number = long.Parse(d.id);
                queue.Enqueue(d);
            }
            long next = 1000;
            while (queue.Count > 0)
                foreach (Match m in Reference.Matches(queue.Dequeue().body))
                    if (byId.TryGetValue(m.Groups[1].Value, out var target) && target.number == 0)
                    {
                        target.number = next++;
                        queue.Enqueue(target);
                    }
            foreach (var d in docs.Where(d => d.number == 0).OrderBy(d => d.type + Reference.Replace(d.body, ""),
                         System.StringComparer.Ordinal))
                d.number = next++;

            var result = new StringBuilder(text.Substring(0, headers[0].Index));
            foreach (var d in docs.OrderBy(d => d.number))
            {
                result.Append("--- !u!").Append(d.type).Append(" &").Append(d.number).Append(d.stripped);
                result.Append(Reference.Replace(d.body,
                    m => byId.TryGetValue(m.Groups[1].Value, out var t) ? "{fileID: " + t.number + "}" : m.Value));
            }
            File.WriteAllText(path, result.ToString());
        }
    }
}
