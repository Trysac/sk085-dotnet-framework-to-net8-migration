#!/bin/sh
# Reports SK085-R01 (System.Web, Global.asax), SK085-R02 (WCF server) and SK085-R05 (GAC, COM, native).
# Output: file:line: RULE message. Usage: scan-blockers.sh <dir>. Exit 0 none, 1 findings, 2 usage error.
# Skips bin/obj, comment lines and projects that already target net8.0 or later (or netstandard2.x).
if [ $# -ne 1 ] || [ ! -d "$1" ]; then
  echo "usage: scan-blockers.sh <dir>" >&2
  exit 2
fi
dir=$1
mods=$(grep -rlE '<TargetFrameworks?>[[:space:]]*(net(8|9|[1-9][0-9])\.[0-9]|netstandard2\.[01])[^;<]*</TargetFrameworks?>' "$dir" \
  --include='*.csproj' --exclude-dir=bin --exclude-dir=obj | sed -e 's,[^/]*$,,' | tr '\n' '|')

# filter <message>: reads file:line:text rows, drops comment lines and files of modern projects.
filter() {
  awk -F: -v mods="$mods" -v msg="$1" '
    BEGIN { n = split(mods, m, "|") }
    {
      p = index($0, ":"); file = substr($0, 1, p - 1)
      rest = substr($0, p + 1); q = index(rest, ":")
      line = substr(rest, 1, q - 1); text = substr(rest, q + 1)
      if (text ~ /^[ \t]*(\/\/|<!--)/) next
      for (i = 1; i <= n; i++) if (m[i] != "" && index(file, m[i]) == 1) next
      print file ":" line ": " msg
    }'
}

{
  grep -rniE 'Include="System\.Web([.,]|")' "$dir" --include='*.csproj' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R01 System.Web reference has no replacement plan'
  grep -rnE '(^|[^A-Za-z0-9_.])System\.Web($|[^A-Za-z0-9_])' "$dir" --include='*.cs' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R01 System.Web namespace used without a replacement plan'
  find "$dir" \( -name bin -o -name obj \) -prune -o -iname Global.asax -print |
    sed -e 's/$/:1:x/' | filter 'SK085-R01 Global.asax has no replacement plan'
  grep -rniwE '(ServiceHost|ServiceContract|ServiceContractAttribute)' "$dir" --include='*.cs' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R02 WCF server API has no .NET 8 server equivalent'
  grep -rnE '(^|[^A-Za-z0-9_.])System\.ServiceModel($|[^A-Za-z0-9_])' "$dir" --include='*.cs' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R02 WCF server API has no .NET 8 server equivalent'
  grep -rniE '<COMReference|<HintPath>[^<]*(GAC_|[\\/]GAC[\\/]|Microsoft\.NET[\\/]assembly)' "$dir" --include='*.csproj' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R05 COM or GAC reference has no .NET 8 plan'
  grep -rniwE '(DllImport|ComImport)' "$dir" --include='*.cs' --exclude-dir=bin --exclude-dir=obj |
    filter 'SK085-R05 native or COM interop needs a .NET 8 plan'
} | LC_ALL=C sort -u | awk '{ print } END { exit (NR > 0) ? 1 : 0 }'
