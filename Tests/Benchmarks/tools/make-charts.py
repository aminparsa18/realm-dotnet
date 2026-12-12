#!/usr/bin/env python3
"""Draws the result charts of one benchmark run.

Usage: make-charts.py <run folder> <output folder>

<run folder> is the folder that holds environment-start.txt and results/*.csv, as written by the Benchmarks.Maui app.
Needs matplotlib (pip install matplotlib). Writes comparison.png and fork-features.png.
"""
import csv
import glob
import os
import sys

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402

REALM, NET, MDS, NET_PLAIN = "Plugin.Maui.Realm", "sqlite-net-pcl", "Microsoft.Data.Sqlite", "sqlite-net-pcl, plain fsync"
COLORS = {REALM: "#2b6cb0", NET: "#dd6b20", MDS: "#718096", NET_PLAIN: "#f6ad55"}


def number(text):
    try:
        return float(text.replace(",", ""))
    except ValueError:
        return float("nan")


def load(run, cls):
    """Returns the rows of one benchmark class as dicts with method, param, mean (ns), error (ns), alloc (B)."""
    path = os.path.join(run, "results", f"PerformanceTests.Comparison.{cls}-report.csv")
    if not os.path.exists(path):
        return []
    rows = []
    with open(path, newline="") as file:
        for r in csv.DictReader(file):
            rows.append({
                "method": r["Method"].strip("'"),
                "param": r.get("Rows") or r.get("Encrypted") or "",
                "mean": number(r["Mean [ns]"]),
                "error": number(r["Error [ns]"]),
                "alloc": number(r["Allocated [B]"]),
            })
    return rows


def engine(method):
    if method.startswith(REALM):
        return REALM
    if method.startswith("sqlite-net-pcl"):
        return NET_PLAIN if "plain fsync" in method else NET
    if method.startswith("Microsoft.Data.Sqlite"):
        return MDS
    return None


def pick(rows, param, include=lambda m: True):
    """Maps engine -> row for one parameter value. Variants that are not the main one are excluded by `include`."""
    result = {}
    for r in rows:
        e = engine(r["method"])
        if e and r["param"] == param and include(r["method"]) and "(WAL, synchronous=NORMAL" not in r["method"] and "DELETE journal" not in r["method"]:
            result[e] = r
    return result


def fmt(ns):
    if ns != ns:
        return "n/a"
    if ns >= 1e9:
        return f"{ns / 1e9:.1f} s"
    if ns >= 1e6:
        return f"{ns / 1e6:.1f} ms"
    if ns >= 1e3:
        return f"{ns / 1e3:.1f} µs"
    return f"{ns:.0f} ns"


def read_kv(path):
    info = {}
    for line in open(path):
        if ": " in line:
            key, value = line.rstrip("\n").split(": ", 1)
            info[key] = value
    return info


def read_environment(run):
    """Reads the first environment file of the run (device, OS, SQLite version are the same in every launch)."""
    files = sorted(glob.glob(os.path.join(run, "environment-*start.txt")))
    return read_kv(files[0]) if files else {}


def thermal_summary(run):
    """Summarises the thermal state at the start and end of every launch of the run."""
    states = []
    for path in sorted(glob.glob(os.path.join(run, "environment-*.txt"))):
        states.append(read_kv(path).get("thermal_state", "?").split(" ")[0])
    if not states:
        return "thermal state unknown"
    counts = {}
    for state in states:
        counts[state] = counts.get(state, 0) + 1
    detail = ", ".join(f"{name} x{count}" for name, count in sorted(counts.items()))
    return f"thermal state at the start and end of {len(states) // 2} launches: {detail}"


def caption(run, extra):
    env = read_environment(run)
    lines = [
        f"{env.get('device', '?')}, {env.get('os', '?')}, {env.get('runtime', '?')}; SQLite {env.get('sqlite_version', '?')} "
        f"(SQLitePCLRaw.bundle_green 2.1.11, {'system library on iOS' if 'iOS' in env.get('os', '') else 'e_sqlite3'}); "
        "sqlite-net-pcl 1.11.285; Microsoft.Data.Sqlite.Core 10.0.14; BenchmarkDotNet 0.15.8; Release build.",
        f"{thermal_summary(run).capitalize()}; plugged in. "
        "Mean per operation, error bars are the 99.9% confidence interval. Shorter is faster; axes are logarithmic unless the label says otherwise.",
    ]
    lines.extend(extra)
    return "\n".join(lines)


def grouped(ax, groups, series_order, title, log=True, headroom=6):
    """groups: list of (label, {series: row}); draws grouped bars on a log axis."""
    headroom_pad = 0
    if not log:
        headroom_pad = max((g[1][s]["mean"] for g in groups for s in g[1]), default=0) * 0.02
    present = [s for s in series_order if any(s in g[1] for g in groups)]
    width = 0.8 / max(len(present), 1)
    for i, series in enumerate(present):
        xs, ys, errs = [], [], []
        for j, (_, data) in enumerate(groups):
            if series in data and data[series]["mean"] == data[series]["mean"]:
                xs.append(j - 0.4 + width * (i + 0.5))
                ys.append(data[series]["mean"])
                errs.append(data[series]["error"] if data[series]["error"] == data[series]["error"] else 0)
        bars = ax.bar(xs, ys, width * 0.92, yerr=errs, color=COLORS[series], label=series, capsize=2, error_kw={"lw": 0.8, "ecolor": "#333"},
                      hatch="//" if series == NET_PLAIN else None, edgecolor="white" if series != NET_PLAIN else "#c05621", linewidth=0.5)
        for x, y, e in zip(xs, ys, errs):
            top = y + (e if e < y * 3 else 0)
            ax.text(x, top * 1.12 if log else top + headroom_pad, fmt(y), ha="center", va="bottom", fontsize=6.5, rotation=90)
    if log:
        ax.set_yscale("log")
    ax.set_xticks(range(len(groups)))
    ax.set_xticklabels([g[0] for g in groups], rotation=22, ha="right", fontsize=8)
    ax.set_ylabel("time per operation (log scale)" if log else "time per operation")
    ax.yaxis.set_major_formatter(matplotlib.ticker.FuncFormatter(lambda v, _: fmt(v)))
    ax.grid(axis="y", alpha=0.25, which="both", lw=0.4)
    ax.set_title(title, loc="left", fontsize=10, fontweight="bold")
    ymin, ymax = ax.get_ylim()
    if log:
        ax.set_ylim(ymin, ymax * headroom)
    else:
        ax.set_ylim(0, ymax * 1.35)
    ax.margins(x=0.01)


def comparison_chart(run, out):
    scenarios = [
        ("Bulk insert\n(all rows, one transaction)", "BulkInsertComparison", None),
        ("Single insert\n+ commit", "SingleInsertComparison", None),
        ("Read by key\n(per lookup)", "ReadByKeyComparison", None),
        ("Query: filter + order\n(~14% of rows)", "QueryFilterOrderComparison", None),
        ("Query: first 20\n(filter + order)", "QueryTopComparison", None),
        ("Count\n(filter, ~10%)", "CountComparison", None),
        ("Update one field\n(by key)", "UpdateComparison", lambda m: "held" not in m and "Update(object)" not in m),
        ("Delete one row\n(by key)", "DeleteOneComparison", None),
        ("Delete ~10% rows\n(by filter)", "DeleteManyComparison", None),
        ("Load all rows\n+ read every column", "EnumerateAllComparison", lambda m: "read all columns" in m),
        ("Relation query\n(link vs join)", "RelationComparison", None),
    ]
    fig, axes = plt.subplots(2, 1, figsize=(15, 11.5))
    for ax, rows_param in zip(axes, ("1000", "10000")):
        groups = []
        for label, cls, include in scenarios:
            data = pick(load(run, cls), rows_param, include or (lambda m: True))
            if data:
                groups.append((label, data))
        grouped(ax, groups, [REALM, NET, MDS, NET_PLAIN], f"{int(rows_param):,} rows")
    axes[0].legend(loc="upper left", ncol=4, fontsize=8, frameon=False, bbox_to_anchor=(0.0, 1.0))
    fig.suptitle("Plugin.Maui.Realm vs SQLite on the same device, same data, same operations", fontsize=13, fontweight="bold", x=0.01, ha="left")
    extra = [
        "SQLite: journal_mode=WAL, synchronous=FULL, fullfsync=ON on Apple (Realm flushes with F_FULLFSYNC), no indexes, default cache. "
        "Not a like-for-like test everywhere: Realm objects are live and lazy, sqlite-net-pcl returns copies; a Realm relation is a link, SQLite's a join.",
        "Memory columns, durability variants and the raw numbers are in the BenchmarkDotNet CSV and markdown next to this image.",
    ]
    fig.text(0.01, 0.005, caption(run, extra), fontsize=7.5, va="bottom", ha="left", color="#333", linespacing=1.4)
    fig.tight_layout(rect=(0, 0.09, 1, 0.97))
    fig.savefig(os.path.join(out, "comparison.png"), dpi=150)
    plt.close(fig)


def fork_chart(run, out):
    fig, axes = plt.subplots(1, 3, figsize=(16, 6.2), gridspec_kw={"width_ratios": [4, 4, 2.4]})

    # a) the LINQ operators this fork adds, 10,000 rows
    agg = load(run, "AggregateComparison")
    take = load(run, "TakeDistinctComparison")
    groups = []
    for label, rows, key in (("Sum", agg, ("Sum",)), ("Average", agg, ("Average", "AVG")), ("Min\n(date)", agg, ("Min",)), ("Max\n(date)", agg, ("Max",)),
                             ("Newest 20\nTake(20)", take, ("Take(20)", "LIMIT 20")), ("First per priority\nDistinctBy", take, ("DistinctBy", "GROUP BY"))):
        data = pick(rows, "10000", lambda m, k=key: any(part.lower() in m.lower() for part in k))
        if data:
            groups.append((label, data))
    grouped(axes[0], groups, [REALM, NET], "LINQ added by this fork, 10,000 rows", headroom=30)

    # b) encryption
    enc = load(run, "EncryptionComparison") + [dict(r, method="Insert 10,000 rows (bulk)") for r in load(run, "EncryptedBulkInsertComparison")]
    names = [("Bulk insert\n10,000 rows", "bulk"), ("Single insert\n+ commit", "Write one row"), ("Read by key\n(per lookup)", "Find by key"),
             ("Query: filter\n+ order", "Filter + order"), ("Load all\n10,000 rows", "Load all")]
    enc_groups = []
    for label, key in names:
        data = {}
        for r in enc:
            if key.lower() in r["method"].lower() or (key == "bulk" and "Insert 10,000" in r["method"]):
                data["Not encrypted" if r["param"] == "False" else "Encrypted (AES-256)"] = r
        if data:
            enc_groups.append((label, data))
    COLORS["Not encrypted"] = "#2b6cb0"
    COLORS["Encrypted (AES-256)"] = "#c53030"
    grouped(axes[1], enc_groups, ["Not encrypted", "Encrypted (AES-256)"], "Realm: encrypted vs not, 10,000 rows", headroom=40)

    # c) open
    opened = load(run, "OpenComparison")
    open_groups = []
    for label, key in (("Realm", "Plugin.Maui.Realm: open"), ("Realm\nencrypted", "Plugin.Maui.Realm (encrypted)"), ("sqlite-net", "sqlite-net-pcl"), ("M.D.Sqlite", "Microsoft.Data.Sqlite")):
        for r in opened:
            if r["method"].startswith(key) and r["param"] == "10000":
                open_groups.append((label, {"Open + first read + close": r}))
    COLORS["Open + first read + close"] = "#4a5568"
    grouped(axes[2], open_groups, ["Open + first read + close"], "Open a database, 10,000 rows", log=False)
    axes[2].get_legend() and axes[2].get_legend().remove()

    axes[0].legend(loc="upper left", fontsize=8, frameon=False)
    axes[1].legend(loc="upper left", fontsize=8, frameon=False)
    fig.suptitle("What this fork adds: LINQ aggregates, Take/DistinctBy, encryption", fontsize=13, fontweight="bold", x=0.01, ha="left")
    extra = [
        "Realm's Sum/Average/Min/Max read every matching row and aggregate in managed code; SQLite aggregates inside the engine (this is a real gap, not a measurement artefact).",
        "Encrypted SQLite needs SQLCipher, a different native library, so it is not part of the comparison. The open benchmark is a warm reopen (library loaded, file cached), not a process cold start.",
    ]
    fig.text(0.01, 0.005, caption(run, extra), fontsize=7.5, va="bottom", ha="left", color="#333", linespacing=1.4)
    fig.tight_layout(rect=(0, 0.14, 1, 0.95))
    fig.savefig(os.path.join(out, "fork-features.png"), dpi=150)
    plt.close(fig)


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    run_folder, out_folder = sys.argv[1], sys.argv[2]
    os.makedirs(out_folder, exist_ok=True)
    import matplotlib.ticker  # noqa: E402,F401
    comparison_chart(run_folder, out_folder)
    fork_chart(run_folder, out_folder)
    print("wrote", glob.glob(os.path.join(out_folder, "*.png")))
