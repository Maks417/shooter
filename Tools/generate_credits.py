"""Write CREDITS.md from Tools/art-sources.json. Run: python Tools/generate_credits.py [--check]."""
import json
import sys
from pathlib import Path

repo = Path(__file__).resolve().parent.parent
data = json.loads((repo / 'Tools' / 'art-sources.json').read_text(encoding='utf-8'))
names = {'CC0-1.0': 'CC0 1.0', 'CC-BY-4.0': 'CC BY 4.0', 'CC-BY-3.0': 'CC BY 3.0'}
lines = ['# Art credits', '',
         'Generated from `Tools/art-sources.json` by `python Tools/generate_credits.py`; do not edit by hand.',
         'Every file of every pack is hash-pinned in that manifest.', '']
for licence in sorted({p['license'] for p in data['packs']}, key=lambda v: (v == 'CC0-1.0', v)):
    lines += [f'## {names.get(licence, licence)}', '']
    for pack in sorted((p for p in data['packs'] if p['license'] == licence), key=lambda p: (p['author'].lower(), p['title'].lower())):
        line = f"- {pack['attribution'].rstrip('.')}." if pack.get('attribution') else f"- [{pack['title']}]({pack['sourceUrl']}) by {pack['author']}."
        lines.append(line)
    lines.append('')
text = '\n'.join(lines)
target = repo / 'CREDITS.md'
if '--check' in sys.argv:
    if not target.exists() or target.read_text(encoding='utf-8') != text:
        print('CREDITS.md is out of date; run python Tools/generate_credits.py')
        sys.exit(1)
    print('CREDITS.md is current')
else:
    target.write_text(text, encoding='utf-8', newline='\n')
    print(f'Wrote {target}')
