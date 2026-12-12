"""Regenerate charts with the Python standard library."""
from pathlib import Path
import csv, statistics
from html import escape
base = Path(__file__).parent
out = []
def text(x,y,value,size=20,color='#eef6ff'):
    out.append(f'<text x="{x}" y="{y}" fill="{color}" font-size="{size}">{escape(str(value))}</text>')

def read(name):
    with (base/name).open(encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))

out.append('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1040 800" width="1040" height="800" font-family="Arial,sans-serif"><rect width="1040" height="800" rx="24" fill="#0c192e"/>')
text(40,55,'ORCHARD DRIFT    /    WINDOWS PLAYER',24,'#83f6da')
text(40,93,'Offscreen render throughput   ·   900 frames per run   ·   VSync off',22)
for i,(size,color) in enumerate([(720,'#66eed1'),(1080,'#ffbc6a')]):
    gpu,cpu,res,version=(base/f'{size}.txt').read_text().splitlines()
    assert res.endswith('x'+str(size))
    data=read(f'{size}.csv')
    ms=[float(r['ms']) for r in data]
    assert len(ms)==900 and min(ms)>0
    memory=[int(r['unity_allocated_bytes'])/2**20 for r in data]
    rss=[int(r['working_set_bytes'])/2**20 for r in read(f'{size}-memory.csv')]
    fps=1000/statistics.mean(ms)
    p95=sorted(ms)[854]
    print(res,round(fps,1),round(p95,3),round(max(memory),2),round(max(rss),2))
    x=44+i*498
    text(x,153,res,28,color)
    text(x,217,f'{fps:,.0f} FPS',42)
    text(x,255,f'P95 frame time   {p95:.3f} ms',21)
    text(x,303,'FPS   /   0–3000   ·   30 frames per bar',18,'#a8bbd0')
    for j in range(30):
        h=30000/sum(ms[j*30:j*30+30])/24
        assert h <= 125
        out.append(f'<rect x="{x+14*j}" y="{448-h:.2f}" width="10" height="{h:.2f}" fill="{color}"/>')
    text(x,485,f'Unity peak     {max(memory):.1f} MiB',21)
    text(x,521,f'Process peak     {max(rss):.1f} MiB',21)
    text(x,574,'Process working set   /   0–400 MiB',18,'#a8bbd0')
    elapsed=[int(r['elapsed_ms']) for r in read(f'{size}-memory.csv')]
    points=' '.join(f'{x+410*t/elapsed[-1]:.1f},{706-m*.30:.1f}' for t,m in zip(elapsed,rss))
    out.append(f'<polyline points="{points}" fill="none" stroke="{color}" stroke-width="4"/>')
    text(x,731,'Launch',16)
    text(x+315,731,f'{elapsed[-1]/1000:.2f} s',16)
text(40,777,gpu+'   /   Unity '+version+'   /   GPU readback included',19,'#a8bbd0')
out.append('</svg>')
(base/'results.svg').write_text('\n'.join(out),encoding='utf8')
