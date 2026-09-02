import csv, sys, statistics as st

def load(path):
    rows = list(csv.DictReader(open(path, encoding="utf-8-sig")))
    for r in rows:
        for k in r: r[k] = float(r[k])
    return rows

def summarize(rows, skip=5):
    body = [r for r in rows if r["t_s"] >= skip]
    out = {}
    out["seconds"] = rows[-1]["t_s"]
    out["mod_ms_per_s_avg"] = st.mean(r["mod_ms_1s"] for r in body)
    out["mod_ms_per_s_p95"] = sorted(r["mod_ms_1s"] for r in body)[int(0.95 * len(body)) - 1]
    out["avg_tick_ms_end"] = body[-1]["avg_tick_ms"]
    out["peak_tick_ms"] = max(r["peak_ms"] for r in body)
    out["avg_dt_ms_mean"] = st.mean(r["avg_dt_ms"] for r in body)
    out["cpu_ms_per_s_avg"] = st.mean(r["cpu_ms_1s"] for r in body)
    out["alloc_mb_per_s_avg"] = st.mean(r["alloc_mb_1s"] for r in body)
    out["gc0_total"] = rows[-1]["gc0"] - rows[0]["gc0"]
    out["gc1_total"] = rows[-1]["gc1"] - rows[0]["gc1"]
    out["gc2_total"] = rows[-1]["gc2"] - rows[0]["gc2"]
    out["blocks_end"] = rows[-1]["blocks"]
    out["blocks_per_s"] = (rows[-1]["blocks"] - rows[0]["blocks"]) / max(1, rows[-1]["t_s"] - rows[0]["t_s"])
    out["chunks_end"] = rows[-1]["chunks"]
    out["active_end"] = rows[-1]["active"]
    return out

a = summarize(load(sys.argv[1])); b = summarize(load(sys.argv[2]))
print("%-22s %14s %14s %10s" % ("metric", sys.argv[3] if len(sys.argv) > 3 else "A", sys.argv[4] if len(sys.argv) > 4 else "B", "ratio"))
for k in a:
    ratio = (b[k] / a[k]) if a[k] else float("nan")
    print("%-22s %14.2f %14.2f %10.3f" % (k, a[k], b[k], ratio))
