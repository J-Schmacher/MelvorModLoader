# mode=check returns 10 only when an update is required. mode=write preserves
# every unrelated line and changes only our reserved autoload entry.
BEGIN {
    mode = ENVIRON["MML_CONFIG_MODE"]
    action = ENVIRON["MML_CONFIG_ACTION"]
    desired = ENVIRON["MML_AUTOLOAD_VALUE"]
    newline = "\n"
    inside = 0
    placed = 0
    count = 0
    correct = 0
}
function owned() {
    if (mode == "write" && action == "add" && !placed) {
        printf "MelvorModLoader=%s%s", desired, newline
        placed = 1
    }
}
{
    line = $0
    if (NR == 1 && line ~ /\r$/) newline = "\r\n"
    sub(/\r$/, "", line)
    sub(/^\357\273\277/, "", line)
    sub(/^[ \t]+/, "", line)
    if (line ~ /^\[[^]]+\][ \t]*(;.*)?$/) {
        if (inside) owned()
        inside = line ~ /^\[autoload\][ \t]*(;.*)?$/
    }
    if (inside && line ~ /^MelvorModLoader[ \t]*=/) {
        count++
        value = line
        sub(/^[^=]*=[ \t]*/, "", value)
        sub(/[ \t]*$/, "", value)
        if (value == desired) correct++
        owned()
        next
    }
    if (mode == "write") printf "%s\n", $0
}
END {
    if (mode == "check") {
        if (action == "remove") exit(count == 0 ? 0 : 10)
        exit(count == 1 && correct == 1 ? 0 : 10)
    }
    if (action == "add" && !placed) {
        if (NR == 0) printf "config_version=5%s", newline
        if (!inside) printf "%s[autoload]%s", newline, newline
        owned()
    }
}
