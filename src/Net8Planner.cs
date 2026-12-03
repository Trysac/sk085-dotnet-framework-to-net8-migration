using System.Globalization;

namespace Trysac.DotnetFrameworkToNet8Migration;

/// <summary>
/// Reads a solution, project or folder of .NET Framework code and builds the migration plan.
/// Nothing is executed, compiled or fetched; sources are only read as text.
/// </summary>
public static class Net8Planner
{
    /// <summary>Maximum number of projects accepted.</summary>
    public const int MaxProjects = 2000;

    /// <summary>Maximum number of relevant files accepted.</summary>
    public const int MaxSourceFiles = 50000;

    /// <summary>Maximum size in bytes of one file that is read.</summary>
    public const long MaxFileBytes = 2_000_000;

    /// <summary>Maximum directory nesting.</summary>
    public const int MaxDepth = 32;

    private static readonly string[] SkippedDirectories = ["bin", "obj", ".git", "node_modules"];

    /// <summary>Builds the plan for a folder, a .sln file or a .csproj file.</summary>
    /// <param name="path">The path to scan.</param>
    /// <returns>Projects from leaf to root and the findings, in a stable order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
    /// <exception cref="MigrationException">The path is missing or unsupported, or a size or depth limit is hit.</exception>
    public static PlanResult Plan(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var full = Path.GetFullPath(path);
        var files = new List<string>();
        string root;
        List<string> projectFiles;
        if (Directory.Exists(full))
        {
            root = full;
            Collect(root, 0, files);
            projectFiles = files.Where(f => HasExt(f, ".csproj")).ToList();
        }
        else if (File.Exists(full))
        {
            var isSln = HasExt(full, ".sln");
            if (!isSln && !HasExt(full, ".csproj"))
            {
                throw new MigrationException("unsupported_path", "path must be a folder, a .sln or a .csproj file");
            }

            root = Path.GetDirectoryName(full) ?? full;
            Collect(root, 0, files);
            projectFiles = isSln ? ReadSln(full, root) : new List<string> { full };
        }
        else
        {
            throw new MigrationException("path_not_found", "path does not exist");
        }

        if (projectFiles.Count > MaxProjects)
        {
            throw new MigrationException("too_many_projects", "more than " + Inv(MaxProjects) + " projects");
        }

        var projs = projectFiles
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(f => Load(f, root))
            .OrderBy(p => p.Rel, StringComparer.Ordinal)
            .ToList();
        AssignFiles(projs, files);

        var findings = new List<Finding>();
        foreach (var p in projs)
        {
            if (!IsModern(p))
            {
                Analyze(p, root, findings);
            }
        }

        var plans = BuildOrder(projs, findings);
        var sorted = findings
            .Distinct()
            .OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.Rule, StringComparer.Ordinal)
            .ThenBy(f => f.Message, StringComparer.Ordinal)
            .ToList();
        return new PlanResult(plans, sorted);
    }

    private static string Inv(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Norm(string path) => path.Replace('\\', '/');

    private static string Rel(string root, string full) => Norm(Path.GetRelativePath(root, full));

    private static bool HasExt(string file, string ext) => file.EndsWith(ext, StringComparison.OrdinalIgnoreCase);

    private static bool IsRelevant(string file)
    {
        var name = Path.GetFileName(file);
        return HasExt(file, ".cs")
            || HasExt(file, ".csproj")
            || name.Equals("packages.config", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Global.asax", StringComparison.OrdinalIgnoreCase);
    }

    private static string ReadLimited(string file)
    {
        if (new FileInfo(file).Length > MaxFileBytes)
        {
            throw new MigrationException("file_too_large", "file exceeds " + MaxFileBytes.ToString(CultureInfo.InvariantCulture) + " bytes: " + Path.GetFileName(file));
        }

        return File.ReadAllText(file);
    }

    private static void Collect(string dir, int depth, List<string> files)
    {
        if (depth > MaxDepth)
        {
            throw new MigrationException("too_deep", "directory nesting exceeds " + Inv(MaxDepth) + " levels");
        }

        var entries = Directory.GetFiles(dir);
        Array.Sort(entries, StringComparer.Ordinal);
        foreach (var file in entries)
        {
            if (!IsRelevant(file))
            {
                continue;
            }

            if (files.Count >= MaxSourceFiles)
            {
                throw new MigrationException("too_many_files", "more than " + Inv(MaxSourceFiles) + " relevant files");
            }

            files.Add(file);
        }

        var subs = Directory.GetDirectories(dir);
        Array.Sort(subs, StringComparer.Ordinal);
        foreach (var sub in subs)
        {
            var name = Path.GetFileName(sub);
            if (SkippedDirectories.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (new DirectoryInfo(sub).Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                continue;
            }

            Collect(sub, depth + 1, files);
        }
    }

    private static List<string> ReadSln(string sln, string root)
    {
        var result = new List<string>();
        foreach (var line in ReadLimited(sln).Split('\n'))
        {
            var m = Patterns.SlnProject().Match(line);
            if (!m.Success || !HasExt(m.Groups[1].Value, ".csproj"))
            {
                continue;
            }

            var project = Path.GetFullPath(Path.Combine(root, Norm(m.Groups[1].Value)));
            if (File.Exists(project))
            {
                result.Add(project);
            }
        }

        return result;
    }

    private static Proj Load(string file, string root)
    {
        var text = ReadLimited(file);
        var dirPath = Path.GetDirectoryName(file) ?? string.Empty;
        var p = new Proj(file, Rel(root, file), dirPath, Norm(dirPath) + "/", text.Split('\n'))
        {
            Sdk = Patterns.SdkProject().IsMatch(text),
        };
        for (var i = 0; i < p.Lines.Length; i++)
        {
            var line = p.Lines[i];
            var pr = Patterns.ProjectReference().Match(line);
            if (pr.Success)
            {
                var target = Path.GetFullPath(Path.Combine(dirPath, Norm(pr.Groups[1].Value)));
                p.Refs.Add((target, i + 1));
            }

            var tf = Patterns.TargetFramework().Match(line);
            if (tf.Success)
            {
                p.Tfms.Add(tf.Groups[1].Value.Trim());
            }

            var tfs = Patterns.TargetFrameworks().Match(line);
            if (tfs.Success)
            {
                foreach (var part in tfs.Groups[1].Value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    p.Tfms.Add(part);
                }
            }

            var lv = Patterns.LegacyVersion().Match(line);
            if (lv.Success)
            {
                p.Tfms.Add("net" + lv.Groups[1].Value.Replace(".", string.Empty, StringComparison.Ordinal));
            }

            var ot = Patterns.OutputType().Match(line);
            if (ot.Success)
            {
                p.Output = ot.Groups[1].Value;
            }
        }

        return p;
    }

    private static void AssignFiles(List<Proj> projs, List<string> files)
    {
        foreach (var file in files)
        {
            if (HasExt(file, ".csproj"))
            {
                continue;
            }

            var norm = Norm(file);
            Proj? owner = null;
            foreach (var p in projs)
            {
                if (norm.StartsWith(p.Dir, StringComparison.OrdinalIgnoreCase)
                    && (owner is null || p.Dir.Length > owner.Dir.Length))
                {
                    owner = p;
                }
            }

            owner?.Files.Add(file);
        }
    }

    private static bool IsModern(Proj p) => p.Tfms.Count > 0 && p.Tfms.All(t => Patterns.ModernTfm().IsMatch(t));

    private static bool IsHost(Proj p) =>
        p.HasGlobalAsax
        || p.Output.Equals("Exe", StringComparison.OrdinalIgnoreCase)
        || p.Output.Equals("WinExe", StringComparison.OrdinalIgnoreCase);

    private static string StrategyOf(Proj p)
    {
        if (IsModern(p))
        {
            return "none";
        }

        if (IsHost(p))
        {
            return "port-direct";
        }

        return p.Blocked ? "multi-target" : "retarget-netstandard2.0";
    }

    private static bool IsEf6(string id) => id.Equals("EntityFramework", StringComparison.OrdinalIgnoreCase);

    private static bool IsEfCore(string id) => id.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase);

    private static void Analyze(Proj p, string root, List<Finding> findings)
    {
        (string File, int Line)? ef6 = null;
        var decision = false;

        for (var i = 0; i < p.Lines.Length; i++)
        {
            var line = p.Lines[i];
            var no = i + 1;
            if (Patterns.EfDecision().IsMatch(line))
            {
                decision = true;
            }

            var rm = Patterns.ReferenceInclude().Match(line);
            if (rm.Success && Patterns.SystemWebName().IsMatch(rm.Groups[1].Value))
            {
                findings.Add(new Finding("SK085-R01", p.Rel, no, "System.Web reference has no replacement plan"));
                p.Blocked = true;
            }

            if (Patterns.ComReference().IsMatch(line))
            {
                findings.Add(new Finding("SK085-R05", p.Rel, no, "COM reference has no .NET 8 plan"));
                p.Blocked = true;
            }
            else if (Patterns.GacHint().IsMatch(line))
            {
                findings.Add(new Finding("SK085-R05", p.Rel, no, "reference resolved from the GAC has no .NET 8 plan"));
                p.Blocked = true;
            }

            var pm = Patterns.PackageReference().Match(line);
            if (pm.Success)
            {
                var id = pm.Groups[1].Value;
                if (IsEf6(id))
                {
                    ef6 ??= (p.Rel, no);
                }

                if (IsEfCore(id))
                {
                    decision = true;
                }
            }
        }

        foreach (var file in p.Files)
        {
            var name = Path.GetFileName(file);
            var rel = Rel(root, file);
            if (name.Equals("Global.asax", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new Finding("SK085-R01", rel, 1, "Global.asax has no replacement plan (ASP.NET Core startup and middleware)"));
                p.Blocked = true;
                p.HasGlobalAsax = true;
            }
            else if (name.Equals("packages.config", StringComparison.OrdinalIgnoreCase))
            {
                var lines = ReadLimited(file).Split('\n');
                for (var i = 0; i < lines.Length; i++)
                {
                    var m = Patterns.PackageId().Match(lines[i]);
                    if (!m.Success)
                    {
                        continue;
                    }

                    var id = m.Groups[1].Value;
                    if (!PackageTable.HasEquivalent(id))
                    {
                        findings.Add(new Finding("SK085-R03", rel, i + 1, "package " + id + " is not in the local table of known .NET 8 equivalents; verify manually"));
                    }

                    if (IsEf6(id))
                    {
                        ef6 ??= (rel, i + 1);
                    }

                    if (IsEfCore(id))
                    {
                        decision = true;
                    }
                }
            }
            else
            {
                AnalyzeSource(p, file, rel, findings, ref ef6, ref decision);
            }
        }

        if (ef6 is { } evidence && !decision)
        {
            findings.Add(new Finding("SK085-R04", evidence.File, evidence.Line, "Entity Framework 6 in use without an EF Core decision; record it with the comment net8-migrate: ef-decision"));
        }
    }

    private static void AnalyzeSource(Proj p, string file, string rel, List<Finding> findings, ref (string File, int Line)? ef6, ref bool decision)
    {
        var text = ReadLimited(file);
        var raw = text.Split('\n');
        var lines = StripNoise(text).Split('\n');
        var web = false;
        var wcf = false;
        var native = false;
        var efUsing = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var no = i + 1;
            if (Patterns.EfDecision().IsMatch(raw[i]))
            {
                decision = true;
            }

            if (!web && Patterns.WebUsing().IsMatch(line))
            {
                web = true;
                p.Blocked = true;
                findings.Add(new Finding("SK085-R01", rel, no, "System.Web namespace used without a replacement plan"));
            }

            if (!wcf && Patterns.WcfServer().IsMatch(line))
            {
                wcf = true;
                p.Blocked = true;
                findings.Add(new Finding("SK085-R02", rel, no, "WCF server API (ServiceHost or ServiceContract) has no .NET 8 server equivalent; plan CoreWCF or gRPC"));
            }

            if (!native && Patterns.NativeInterop().IsMatch(line))
            {
                native = true;
                p.Blocked = true;
                findings.Add(new Finding("SK085-R05", rel, no, "native or COM interop (DllImport or ComImport) needs a .NET 8 plan"));
            }

            if (!efUsing && Patterns.Ef6Using().IsMatch(line))
            {
                efUsing = true;
                ef6 ??= (rel, no);
            }
        }
    }

    /// <summary>Blanks comments, string and char literals, keeping line breaks so line numbers stay valid.</summary>
    private static string StripNoise(string text)
    {
        var sb = new System.Text.StringBuilder(text.Length);
        var i = 0;
        var n = text.Length;
        while (i < n)
        {
            var c = text[i];
            var next = i + 1 < n ? text[i + 1] : '\0';
            if (c == '/' && next == '/')
            {
                while (i < n && text[i] != '\n')
                {
                    sb.Append(' ');
                    i++;
                }
            }
            else if (c == '/' && next == '*')
            {
                sb.Append("  ");
                i += 2;
                while (i < n && !(text[i] == '*' && i + 1 < n && text[i + 1] == '/'))
                {
                    sb.Append(text[i] == '\n' ? '\n' : ' ');
                    i++;
                }

                if (i < n)
                {
                    sb.Append("  ");
                    i += 2;
                }
            }
            else if (c is '"' or '\'')
            {
                var verbatim = c == '"' && i > 0 && text[i - 1] == '@';
                sb.Append(c);
                i = SkipLiteral(text, i + 1, c, verbatim, sb);
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }

        return sb.ToString();
    }

    private static int SkipLiteral(string text, int start, char quote, bool verbatim, System.Text.StringBuilder sb)
    {
        var i = start;
        var n = text.Length;
        while (i < n)
        {
            var d = text[i];
            if (d == quote)
            {
                if (verbatim && i + 1 < n && text[i + 1] == quote)
                {
                    sb.Append("  ");
                    i += 2;
                    continue;
                }

                sb.Append(quote);
                return i + 1;
            }

            if (d == '\n' && !verbatim)
            {
                return i;
            }

            if (d == '\\' && !verbatim && i + 1 < n && text[i + 1] != '\n')
            {
                sb.Append("  ");
                i += 2;
                continue;
            }

            sb.Append(d == '\n' ? '\n' : ' ');
            i++;
        }

        return i;
    }

    private static HashSet<int> Reach(int start, List<int>[] deps, bool[] done)
    {
        var seen = new HashSet<int>();
        var stack = new Stack<int>();
        foreach (var d in deps[start])
        {
            if (!done[d] && seen.Add(d))
            {
                stack.Push(d);
            }
        }

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            foreach (var d in deps[current])
            {
                if (!done[d] && seen.Add(d))
                {
                    stack.Push(d);
                }
            }
        }

        return seen;
    }

    private static List<ProjectPlan> BuildOrder(List<Proj> projs, List<Finding> findings)
    {
        var n = projs.Count;
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < n; i++)
        {
            index[Norm(projs[i].Full)] = i;
        }

        var deps = new List<int>[n];
        var dependents = new List<int>[n];
        for (var i = 0; i < n; i++)
        {
            deps[i] = new List<int>();
            dependents[i] = new List<int>();
        }

        var refLine = new Dictionary<(int, int), int>();
        for (var i = 0; i < n; i++)
        {
            foreach (var (target, line) in projs[i].Refs)
            {
                if (index.TryGetValue(Norm(target), out var j) && !deps[i].Contains(j))
                {
                    deps[i].Add(j);
                    dependents[j].Add(i);
                    refLine[(i, j)] = line;
                }
            }

            deps[i].Sort();
        }

        var remaining = new int[n];
        for (var i = 0; i < n; i++)
        {
            remaining[i] = deps[i].Count;
        }

        var done = new bool[n];
        var order = new List<int>();
        while (true)
        {
            var next = -1;
            for (var i = 0; i < n; i++)
            {
                if (!done[i] && remaining[i] == 0)
                {
                    next = i;
                    break;
                }
            }

            if (next < 0)
            {
                break;
            }

            done[next] = true;
            order.Add(next);
            foreach (var d in dependents[next])
            {
                remaining[d]--;
            }
        }

        var inCycle = new bool[n];
        var stuck = Enumerable.Range(0, n).Where(i => !done[i]).ToList();
        foreach (var s in stuck)
        {
            var reach = Reach(s, deps, done);
            if (!reach.Contains(s))
            {
                continue;
            }

            inCycle[s] = true;
            var component = new List<int> { s };
            foreach (var t in reach)
            {
                if (t != s && Reach(t, deps, done).Contains(s))
                {
                    component.Add(t);
                }
            }

            component.Sort();
            if (component[0] != s)
            {
                continue;
            }

            var member = deps[s].First(component.Contains);
            var names = string.Join(", ", component.Select(c => projs[c].Name));
            findings.Add(new Finding("SK085-R06", projs[s].Rel, refLine[(s, member)], "project reference cycle prevents a migration order: " + names));
        }

        var sequence = new List<int>(order);
        sequence.AddRange(stuck);
        var plans = new List<ProjectPlan>(n);
        for (var k = 0; k < sequence.Count; k++)
        {
            var idx = sequence[k];
            var p = projs[idx];
            plans.Add(new ProjectPlan(
                k + 1,
                p.Name,
                p.Rel,
                p.Sdk ? "sdk" : "legacy",
                p.Tfms.Count == 0 ? "unknown" : string.Join(';', p.Tfms),
                StrategyOf(p),
                deps[idx].Select(d => projs[d].Name).ToList(),
                inCycle[idx]));
        }

        return plans;
    }

    private sealed class Proj
    {
        public Proj(string full, string rel, string dirPath, string dir, string[] lines)
        {
            Full = full;
            Rel = rel;
            DirPath = dirPath;
            Dir = dir;
            Lines = lines;
        }

        public string Full { get; }

        public string Rel { get; }

        public string DirPath { get; }

        public string Dir { get; }

        public string[] Lines { get; }

        public string Name => Path.GetFileNameWithoutExtension(Full);

        public bool Sdk { get; init; }

        public string Output { get; set; } = "Library";

        public bool Blocked { get; set; }

        public bool HasGlobalAsax { get; set; }

        public List<string> Tfms { get; } = new();

        public List<(string Full, int Line)> Refs { get; } = new();

        public List<string> Files { get; } = new();
    }
}
