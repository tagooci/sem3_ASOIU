using System.Globalization;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;
const char Sep = ';';

try
{
    if (args.Length == 0) throw new ArgumentException("Укажи режим: projection, where, join или group_avg");

    var mode = args[0].ToLower();
    CsvTable result = mode switch
    {
        "projection" => Projection(ReadCsv(Console.In, Sep), args[1]),
        "where" => Where(ReadCsv(Console.In, Sep), args[1], args[2]),
        "join" => Join(ReadFile(args[1]), ReadFile(args[2]), args[3], args[4]),
        "group_avg" => GroupAvg(ReadCsv(Console.In, Sep), args[1], args[2]),
        _ => throw new ArgumentException("Неизвестный режим")
    };
    WriteCsv(Console.Out, result, Sep);
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
}

static CsvTable ReadCsv(TextReader r, char s)
{
    var headers = r.ReadLine()?.Split(s) ?? throw new Exception("Нет заголовков");
    var rows = new List<CsvRow>();
    for (string? line; (line = r.ReadLine()) is not null;)
        if (!string.IsNullOrWhiteSpace(line)) rows.Add(new CsvRow(line.Split(s)));
    return new CsvTable(headers, rows);
}

static CsvTable ReadFile(string name)
{
    using var r = File.OpenText(name + ".csv");
    return ReadCsv(r, Sep);
}

static void WriteCsv(TextWriter w, CsvTable t, char s)
{
    w.WriteLine(string.Join(s, t.Headers));
    foreach (var row in t.Rows) w.WriteLine(string.Join(s, row.Fields));
}

static CsvTable Projection(CsvTable t, string col)
{
    var i = Col(t, col);
    return new CsvTable([col], t.Rows.Select(r => new CsvRow([r.Fields[i]])).ToList());
}

static CsvTable Where(CsvTable t, string col, string value)
{
    var i = Col(t, col);
    return new CsvTable(t.Headers, t.Rows.Where(r => r.Fields[i] == value).ToList());
}

static CsvTable Join(CsvTable l, CsvTable r, string leftKey, string rightKey)
{
    var li = Col(l, leftKey);
    var ri = Col(r, rightKey);
    var rows = from a in l.Rows
               from b in r.Rows
               where a.Fields[li] == b.Fields[ri]
               select new CsvRow([.. a.Fields, .. b.Fields]);
    return new CsvTable([.. l.Headers, .. r.Headers], rows.ToList());
}

static CsvTable GroupAvg(CsvTable t, string groupCol, string valueCol)
{
    var gi = Col(t, groupCol);
    var vi = Col(t, valueCol);
    var rows = t.Rows.GroupBy(r => r.Fields[gi])
        .Select(g => new CsvRow([
            g.Key,
            g.Average(r => double.Parse(r.Fields[vi], CultureInfo.InvariantCulture))
             .ToString("F2", CultureInfo.InvariantCulture)
        ]))
        .ToList();
    return new CsvTable([groupCol, "avg_" + valueCol], rows);
}

static int Col(CsvTable t, string name)
{
    var i = Array.IndexOf(t.Headers, name);
    return i < 0 ? throw new ArgumentException($"Колонка {name} не найдена") : i;
}

record CsvRow(string[] Fields);
record CsvTable(string[] Headers, List<CsvRow> Rows);
