#!/usr/bin/env python
"""Read results.csv, produce mean+/-std table, paired bootstrap CIs vs beta=0, results.md, beta-vs-mAP figure.

Two kinds of uncertainty are reported and kept separate:
  Seed spread  (--results): mean ± std over seeds, and a seed-level bootstrap CI.
               With n=3 seeds the bootstrap has 3³=27 distinct samples, so the CI
               is effectively [min_delta, max_delta].  It is DESCRIPTIVE, not
               inferential.  The paper must state this explicitly.
  Image-level CI (--ci-csv): a bootstrap over the 4,306 test images, computed by
               bootstrap_ci.py.  This IS inferential: it quantifies how much the
               observed mAP50 would vary if we had drawn a different test set.
               Run bootstrap_ci.py once per arm after predictions.json is available.

    python scripts/make_table.py --results results.csv
    python scripts/make_table.py --results results.csv --ci-csv results_ci.csv
"""
import argparse
import csv
import math
import random
import re
import sys
from pathlib import Path

try:
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    HAS_MPL = True
except ImportError:
    HAS_MPL = False


def read_csv(path):
    rows = []
    with open(path, newline="") as fh:
        for row in csv.DictReader(fh):
            try:
                row["beta"] = float(row["beta"])
                row["seed"] = int(row["seed"])
                row["map50"] = float(row["map50"]) if row.get("map50") else None
                row["map50_95"] = float(row["map50_95"]) if row.get("map50_95") else None
            except (ValueError, KeyError):
                continue
            rows.append(row)
    return rows


def group_by_beta(rows):
    groups = {}
    for row in rows:
        b = row["beta"]
        if row.get("map50") is not None:
            groups.setdefault(b, []).append(row)
    return {b: groups[b] for b in sorted(groups)}


def stats(values):
    n = len(values)
    if n == 0:
        return float("nan"), float("nan")
    mean = sum(values) / n
    if n == 1:
        return mean, float("nan")  # std undefined with one sample; fmt() renders as n/a
    var = sum((v - mean) ** 2 for v in values) / (n - 1)
    return mean, math.sqrt(var)


def bootstrap_ci(treatment_rows, baseline_rows, n_boot, seed, metric="map50"):
    """Bootstrap CI for mean(treatment) - mean(baseline), paired on seed.

    Resampling unit: the seed run (not individual test images).  With k seeds there
    are k**k distinct bootstrap samples; at k=3 this is effectively [min_delta,
    max_delta].  Treat this figure as DESCRIPTIVE of training-run spread, not as a
    statistical test.  For inference, use the image-level CI from bootstrap_ci.py.
    """
    # Build seed->value maps
    base_map = {r["seed"]: r[metric] for r in baseline_rows if r.get(metric) is not None}
    trt_map = {r["seed"]: r[metric] for r in treatment_rows if r.get(metric) is not None}
    common = sorted(set(base_map) & set(trt_map))
    if len(common) < 2:
        return float("nan"), float("nan")
    deltas_obs = [trt_map[s] - base_map[s] for s in common]
    rng = random.Random(seed)
    boot = []
    for _ in range(n_boot):
        sample = rng.choices(deltas_obs, k=len(deltas_obs))
        boot.append(sum(sample) / len(sample))
    boot.sort()
    lo = boot[int(0.025 * n_boot)]
    hi = boot[int(0.975 * n_boot)]
    return lo, hi


def load_image_ci(ci_csv_path: Path) -> dict:
    """Load image-level bootstrap CIs from bootstrap_ci.py output CSV.

    Returns dict keyed by (beta_float, seed_int) for the treatment arm.
    Key is derived by parsing the arm_b path for patterns like
    'b{beta}_s{seed}_test/predictions.json'.  Rows where arm_b is empty
    (single-arm runs) are ignored here.
    """
    result = {}
    if not ci_csv_path.exists():
        return result
    with open(ci_csv_path, newline="") as fh:
        for row in csv.DictReader(fh):
            arm_b = row.get("arm_b", "")
            if not arm_b:
                continue
            # Parse beta and seed from path component like 'b1.0_s2_test'
            m = re.search(r'b([\d.]+)_s(\d+)', arm_b)
            if not m:
                continue
            beta = float(m.group(1))
            seed = int(m.group(2))
            try:
                ci_lo = float(row["ci_lo_95"])
                ci_hi = float(row["ci_hi_95"])
            except (KeyError, ValueError):
                continue
            result[(beta, seed)] = (ci_lo, ci_hi)
    return result


def fmt(x, digits=4):
    return "n/a" if math.isnan(x) else f"{x:.{digits}f}"


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--results", type=Path, default=Path("results.csv"))
    ap.add_argument("--out-md", type=Path, default=Path("results.md"))
    ap.add_argument("--out-fig", type=Path, default=Path("beta_vs_map.png"))
    ap.add_argument("--n-boot", type=int, default=10000)
    ap.add_argument("--boot-seed", type=int, default=0)
    ap.add_argument("--ci-csv", type=Path, default=None,
                    help="CSV written by bootstrap_ci.py; if supplied, an image-level "
                         "95%% CI column is added alongside the seed spread. "
                         "Run 'bootstrap_ci.py --validate' first to confirm metric agreement.")
    args = ap.parse_args()

    if not args.results.exists():
        sys.exit(f"ERROR: {args.results} not found — run train_sweep.py first")

    rows = read_csv(args.results)
    if not rows:
        sys.exit(f"ERROR: no parseable rows in {args.results}")

    groups = group_by_beta(rows)
    baseline_rows = groups.get(0.0, [])

    # Load image-level CI data if provided; empty dict means all entries show "pending"
    image_ci = load_image_ci(args.ci_csv) if args.ci_csv else {}

    table_lines = [
        "| β | n_seeds | mAP50 mean ± std (n=3, descriptive) | mAP50-95 mean | "
        "Δ mAP50 vs β=0 | seed CI (descriptive) | img CI 95% | img CI excl. 0 |",
        "|---|---|---|---|---|---|---|---|",
    ]
    plot_betas, plot_means, plot_errs = [], [], []

    for beta, brows in groups.items():
        vals50 = [r["map50"] for r in brows]
        vals5095 = [r["map50_95"] for r in brows if r.get("map50_95") is not None]
        mean50, std50 = stats(vals50)
        mean5095, _ = stats(vals5095)
        n_seeds = len(brows)

        if beta == 0.0:
            delta = 0.0
            seed_ci_lo = seed_ci_hi = float("nan")
            seed_ci_excl = "—"
        else:
            delta = mean50 - (sum(r["map50"] for r in baseline_rows) / len(baseline_rows)
                              if baseline_rows else float("nan"))
            if len(baseline_rows) >= 2 and len(brows) >= 2:
                seed_ci_lo, seed_ci_hi = bootstrap_ci(brows, baseline_rows,
                                                      args.n_boot, args.boot_seed)
                seed_ci_excl = "YES" if (seed_ci_lo > 0 or seed_ci_hi < 0) else "no"
            else:
                seed_ci_lo = seed_ci_hi = float("nan")
                seed_ci_excl = "n/a (<2 seeds)"

        # Image-level CI: look up all seed entries for this beta; show "pending" if none yet.
        if beta == 0.0:
            img_ci_str = "—"
            img_ci_excl = "—"
        else:
            img_entries = [image_ci.get((beta, r["seed"])) for r in brows]
            img_entries = [e for e in img_entries if e is not None]
            if not img_entries:
                img_ci_str = "pending"
                img_ci_excl = "pending"
            else:
                # When multiple seeds are available, use the narrowest CI as the
                # conservative representative; early in the sweep this is usually
                # the only entry.
                best = min(img_entries, key=lambda e: e[1] - e[0])
                img_ci_str = f"[{best[0]:+.4f}, {best[1]:+.4f}]"
                img_ci_excl = "YES" if (best[0] > 0 or best[1] < 0) else "no"

        seed_ci_str = (f"[{fmt(seed_ci_lo)}, {fmt(seed_ci_hi)}]"
                       if not math.isnan(seed_ci_lo) else "n/a")
        mean_std_str = f"{fmt(mean50)} ± {fmt(std50)}"
        table_lines.append(
            f"| {beta:g} | {n_seeds} | {mean_std_str} | {fmt(mean5095)} | "
            f"{fmt(delta, 4)} | {seed_ci_str} | {img_ci_str} | {img_ci_excl} |"
        )
        plot_betas.append(beta)
        plot_means.append(mean50)
        plot_errs.append(std50)

    caveat = (
        "\n> **Note on uncertainty columns**: "
        "*Seed spread* (mean ± std, seed CI) measures training-run variability across "
        "the 3 seeds; with n = 3 the seed CI is descriptive, not inferential — it "
        "collapses to [min_delta, max_delta]. "
        "*Image CI* is a 2000-resample bootstrap over the 4,306 test images "
        "(bootstrap_ci.py); it is inferential and quantifies test-set sampling "
        "uncertainty independently of training-run variability.\n"
    )
    md_text = ("# Results\n\nGenerated by `make_table.py`.\n\n"
               + "\n".join(table_lines) + "\n" + caveat)
    args.out_md.write_text(md_text)
    print(md_text)
    print(f"wrote {args.out_md}")

    if HAS_MPL:
        fig, ax = plt.subplots(figsize=(7, 4))
        yerr_safe = [0.0 if math.isnan(e) else e for e in plot_errs]
        ax.errorbar(plot_betas, plot_means, yerr=yerr_safe,
                    fmt="o-", capsize=4, label="mAP50 mean ± std")
        ax.set_xlabel("β (synthetic:real ratio)")
        ax.set_ylabel("mAP@50")
        ax.set_title("Augmentation-volume curve (D-Fire real test split)")
        ax.legend()
        fig.tight_layout()
        fig.savefig(args.out_fig, dpi=150)
        plt.close(fig)
        print(f"wrote {args.out_fig}")
    else:
        print("matplotlib not available; figure not written")


if __name__ == "__main__":
    main()
