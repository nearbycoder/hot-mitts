#!/usr/bin/env python3
"""Reads the table of a robot run (tools/sim.sh) and prints when things happened: tools/pace.py build/sim/a.csv [...]"""
import csv, sys
for f in sys.argv[1:]:
    rows = list(csv.reader(open(f)))[1:]; sizes, frees, keeps, lost, last = [], [], [], 0, ''
    for r in rows:
        m = float(r[0])
        for n in r[7].split('; '):
            if n.startswith('SIZE'): sizes.append(f"{n[5:]}:{m:.0f}")
            if n.startswith('free'): frees.append(f"{m:.0f}")
            if n.startswith('keepsake'): keeps.append(f"{m:.0f}")
        if 'LOST' in r[7] or 'STUCK' in r[7]: lost += .25
    print(f"{f}: {float(rows[-1][0]):.0f} min, thaw {float(rows[-1][1]):.0%} | sizes {' '.join(sizes)} | lost {lost:.1f} min")
    step = 5; line = []
    for k in range(step, int(float(rows[-1][0])) + step, step):
        r = min(rows, key=lambda r: abs(float(r[0]) - k)); line.append(f"{k}': {float(r[1])*100:.0f}% {r[3]}s {r[5]}p")
    print('  ' + '  '.join(line)); print('  neighbours', ' '.join(frees)); print('  keepsakes', ' '.join(keeps))
    buys = []; prev = 0; n = 0
    for r in rows:
        if int(r[5]) > prev: buys.append(float(r[0])); prev = int(r[5])
    gaps = sorted(((b - a, a) for a, b in zip(buys, buys[1:])), reverse=True)[:6]; print('  longest waits between patches', ' '.join(f"{g:.1f} at {a:.0f}" for g, a in gaps))
