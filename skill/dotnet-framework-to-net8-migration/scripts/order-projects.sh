#!/bin/sh
# Prints the leaf-to-root order of the .csproj files below a folder and SK085-R06 for cycles.
# Usage: order-projects.sh <dir>. Exit 0 ordered, 1 cycle found, 2 usage error.
if [ $# -ne 1 ] || [ ! -d "$1" ]; then
  echo "usage: order-projects.sh <dir>" >&2
  exit 2
fi
find "$1" -name '*.csproj' | LC_ALL=C sort | while read -r file; do
  awk '
    function base(path,   n, parts) {
      gsub(/\\/, "/", path)
      n = split(path, parts, "/")
      path = parts[n]
      sub(/\.csproj$/, "", path)
      return path
    }
    BEGIN { me = base(ARGV[1]); print "node " me " " ARGV[1] }
    /<ProjectReference/ {
      if (match($0, /Include="[^"]*"/)) {
        dep = substr($0, RSTART + 9, RLENGTH - 10)
        print "edge " me " " base(dep)
      }
    }
  ' "$file" < /dev/null
done | awk '
  $1 == "node" { count++; names[count] = $2; nodes[$2] = $3 }
  $1 == "edge" { deps[$2] = deps[$2] " " $3 }
  END {
    for (i = 2; i <= count; i++) {
      v = names[i]
      j = i - 1
      while (j >= 1 && names[j] > v) { names[j + 1] = names[j]; j-- }
      names[j + 1] = v
    }
    emitted = 0
    progress = 1
    while (progress) {
      progress = 0
      for (i = 1; i <= count && !progress; i++) {
        cand = names[i]
        if (cand in done) continue
        ready = 1
        m = split(deps[cand], list, " ")
        for (k = 1; k <= m; k++) {
          if ((list[k] in nodes) && !(list[k] in done)) ready = 0
        }
        if (ready) {
          done[cand] = 1
          emitted++
          print "order " emitted ": " cand
          progress = 1
        }
      }
    }
    stuck = ""
    first = ""
    for (i = 1; i <= count; i++) {
      if (!(names[i] in done)) {
        stuck = stuck " " names[i]
        if (first == "") first = names[i]
      }
    }
    if (stuck != "") {
      print nodes[first] ":1: SK085-R06 projects in or behind a reference cycle:" stuck
      exit 1
    }
    exit 0
  }
'
