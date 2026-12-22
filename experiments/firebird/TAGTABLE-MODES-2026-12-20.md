# Firebird tag-table modes (2026-12-20)

`AKKA_PERSISTENCE_SQL_BENCH_ITERATIONS=21`, median msg/s. Each result is from its own process and its own container; pass 2 runs the specs in reverse order. Windows 11, Ryzen 9 7945HX, .NET 10, Release, Firebird 5 (`firebirdsql/firebird:5`) in local Docker Desktop. Produced with `experiments/pg-single-statement-insert/bench-tagtable-modes.sh firebird <outdir>`. The 21-iteration numbers are only comparable within this table and the other TAGTABLE-MODES files from the same date.

Ratios use the average of both passes: multiples (×) against `off`, percentages against `inline`.

**Firebird 5 (Docker), tagged perf specs, 2 tags per event** (msg/s, run 1 / run 2)

| Test | off | inline | parameterized | inline vs off | parameterized vs off | parameterized vs inline |
|---|---|---|---|---|---|---|
| PersistAll | 464 / 462 | 851 / 820 | 839 / 852 | 1.8× | 1.8× | +1% |
| PersistAllAsync | 429 / 481 | 769 / 861 | 751 / 761 | 1.8× | 1.7× | −7% |
| PersistGroup100 (total) | 474 / 459 | 818 / 820 | 810 / 813 | 1.8× | 1.7× | −1% |
| Persist | 185 / 181 | 181 / 184 | 182 / 184 | 1.00× | 1.00× | +0% |

- Both tag-table insert modes are about 1.7–1.8× `off` on every multi-event test.
- Inline and parameterized are close. The −7% on `PersistAllAsync` is within the run-to-run spread: inline itself varied from 769 to 861 msg/s between passes.
- `Persist` is level with `off`, as on the other databases since #617 (single tagged events use the `off` path).
