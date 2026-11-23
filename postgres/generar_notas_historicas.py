"""Synthetic historical grades CSV for the SIRAR ETL (second source of the dw).

History of cohort 2022 for cycles 2022-01 to 2023-02, before the OLTP window
(the OLTP starts with cohort 2023 in 2023-01), so both sources never overlap.
Each student follows a trajectory that respects prerequisites (R1), retakes
failed modules and never retakes an approved one. Deterministic: same file on
every run.

Usage: python3 generar_notas_historicas.py [output.csv]
"""

import csv
import random
import sys

OUTPUT = sys.argv[1] if len(sys.argv) > 1 else "notas_historicas.csv"
TOTAL_ROWS = 500
COHORT = 2022
CAREER = "IDS"
CYCLES = ["2022-01", "2022-02", "2023-01", "2023-02"]
HARD_MODULES = {"COIDS0104", "COIDS1104", "COIDS1204", "COIDS1504"}

# study plan (same as 04_seed_oltp.sql): suggested cycle -> module codes
MODULES_BY_CYCLE = {
    1: ["COIDS0104", "COIDS0204", "COIDS0304", "COIDS0404", "COIDS0504"],
    2: ["COIDS0604", "COIDS0704", "COIDS0804", "COIDS0904", "COIDS1004"],
    3: ["COIDS1104", "COIDS1204", "COIDS1304", "COIDS1404"],
    4: ["COIDS1504", "COIDS1604", "COIDS1704", "COIDS1804"],
}

# (module, prerequisite) pairs for the modules above
PREREQUISITES = [
    ("COIDS0604", "COIDS0104"), ("COIDS0704", "COIDS0204"), ("COIDS0804", "COIDS0304"),
    ("COIDS0904", "COIDS0404"), ("COIDS1004", "COIDS0404"), ("COIDS1104", "COIDS0604"),
    ("COIDS1204", "COIDS0704"), ("COIDS1304", "COIDS0804"), ("COIDS1404", "COIDS1004"),
    ("COIDS1504", "COIDS1104"), ("COIDS1604", "COIDS1204"), ("COIDS1704", "COIDS1304"),
    ("COIDS1804", "COIDS1404"),
]

SUGGESTED = {code: cycle for cycle, codes in MODULES_BY_CYCLE.items() for code in codes}
REQUIRES = {}
for module, prerequisite in PREREQUISITES:
    REQUIRES.setdefault(module, set()).add(prerequisite)


def profile_of(number):
    # same rule as the oltp seed
    bucket = (number * 37) % 100
    if bucket < 30:
        return "DESTACADO"
    if bucket < 75:
        return "REGULAR"
    return "RIESGO"


def simulate(number, rng):
    profile = profile_of(number)
    carnet = f"{(number * 7919 + 2203) % 10000:04d}{COHORT % 100:02d}"
    approved, failed, rows = set(), set(), []

    for semester, cycle in enumerate(CYCLES, start=1):
        load = {"DESTACADO": 5, "REGULAR": rng.randint(4, 5)}.get(profile, rng.randint(2, 3))
        candidates = [
            code for code in SUGGESTED
            if SUGGESTED[code] <= semester
            and code not in approved
            and REQUIRES.get(code, set()) <= approved
        ]
        candidates.sort(key=lambda code: (code not in failed, SUGGESTED[code], rng.random()))

        cycle_approved = set()
        for code in candidates[:load]:
            base = {"DESTACADO": 0.95, "REGULAR": 0.85}.get(profile, 0.60)
            pass_rate = base - (0.20 if code in HARD_MODULES else 0.0)
            withdraw_rate = 0.08 if profile == "RIESGO" else 0.03

            if rng.random() < withdraw_rate:
                grade, status = 0.00, "RETIRADO"
            elif rng.random() < pass_rate:
                low = 8.00 if profile == "DESTACADO" else 7.00
                grade, status = round(rng.uniform(low, 10.00), 2), "APROBADO"
            else:
                grade, status = round(rng.uniform(2.00, 6.99), 2), "REPROBADO"

            rows.append([carnet, COHORT, CAREER, cycle, code, f"{grade:.2f}", status])
            if status == "APROBADO":
                cycle_approved.add(code)
            else:
                failed.add(code)

        # results unlock modules only from the next cycle
        approved |= cycle_approved
        failed -= approved

    return rows


def main():
    rng = random.Random(2022)
    rows, number = [], 0
    while len(rows) < TOTAL_ROWS:
        number += 1
        rows.extend(simulate(number, rng))

    # trim the last student's latest rows to keep exactly TOTAL_ROWS
    rows = rows[:TOTAL_ROWS]

    with open(OUTPUT, "w", newline="", encoding="utf-8") as handle:
        writer = csv.writer(handle, lineterminator="\n")
        writer.writerow(["carnet_estudiante", "cohorte", "codigo_carrera", "codigo_ciclo",
                         "codigo_modulo", "nota_final", "estado_evaluacion"])
        writer.writerows(rows)

    print(f"{len(rows)} registros de {number} estudiantes (cohorte {COHORT}) -> {OUTPUT}")


if __name__ == "__main__":
    main()
