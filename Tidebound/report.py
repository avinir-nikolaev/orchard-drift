"""Generate the comparison from the six paired player runs."""
import csv
from math import ceil
from pathlib import Path
from statistics import mean, median

folder = Path(__file__).resolve().parent
with (folder / 'comparison.csv').open(encoding='utf-8-sig') as stream:
    rows = list(csv.DictReader(stream))
assert len(rows) == 1440

def p95(series):
    return sorted(series)[ceil(len(series) * .95)-1]

def summarize(data):
    sim = [float(r['ecs_ms']) for r in data]
    total = [float(r['render_inclusive_ms']) for r in data]
    assert all(0 < a <= b for a,b in zip(sim,total))
    return [median(sim), p95(sim), median(total), p95(total), 1000/mean(total),
            max(int(r['allocated_bytes']) for r in data)/2**20]

lines = ['| Run | Method | ECS median | ECS P95 | Render incl. median | Render incl. P95 | Workloads/s | Peak MiB |',
         '|---|---|---:|---:|---:|---:|---:|---:|']
for i,variant in enumerate(['pairs','grid','grid','pairs','pairs','grid'],1):
    run = [r for r in rows if int(r['run']) == i]
    assert [int(r['frame']) for r in run] == list(range(240))
    assert all(r['variant']==variant for r in run)
    lines.append(f'| {i} | {variant} | '+' | '.join(f'{n:.3f}' for n in summarize(run))+' |')

before,after = [summarize([r for r in rows if r['variant']==v]) for v in ['pairs','grid']]
def row(label, data):
    return '| All | '+label+' | '+' | '.join(f'{n:.3f}' for n in data)+' |'
lines += [row('pairs',before),row('grid',after)]
print('\n'.join(lines))
(folder/'runs.md').write_text('# Timing samples\n\nTimes in milliseconds. The pooled rows use all 720 samples per method.\n\n'+'\n'.join(lines)+'\n',encoding='utf8')
svg = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1040 680" width="1040" height="680" font-family="Arial,sans-serif"><rect width="1040" height="680" rx="26" fill="#09182c"/>']
def text(x,y,s,size=25,c='#f7fbff'):
    svg.append(f'<text x="{x}" y="{y}" font-size="{size}" fill="{c}">{s}</text>')
text(48,57,'TIDEBOUND     /     2,048 FISH     /     720 SAMPLES PER METHOD',23,'#71e6d0')
text(48,123,f'{before[0]/after[0]:.2f}× faster median ECS update',46)
for col,(k,label) in enumerate([(0,'ECS median'),(3,'Render-inclusive P95'),(5,'Peak allocated memory')]):
    y = 183 + 151*col
    text(48,y,label,26)
    for j,(data,color,method) in enumerate([(before,'#ffb574','All pairs'),(after,'#58dfc5','Grid')]):
        yy = y + 38 + j*40
        text(48,yy,method,22,color)
        length=622*data[k]/max(before[k],after[k])
        svg.append(f'<rect x="202" y="{yy-18}" width="{length:.2f}" height="19" rx="6" fill="{color}"/>')
        text(846,yy,f'{data[k]:.3f} ms' if k!=5 else f'{data[k]:.1f} MiB',23,color)
text(48,643,'Windows   /   1280 × 720 offscreen   /   One scale per pair   /   Lower is better',21,'#b7cada')
svg.append('</svg>')
(folder/'results.svg').write_text('\n'.join(svg),encoding='utf8')
