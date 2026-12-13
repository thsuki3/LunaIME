"""Build the offline Rime vocabulary deterministically without a Python runtime dependency in Luna."""
from pathlib import Path
import re
root = Path(__file__).resolve().parents[1]
words = {}
for path in ('deps/rime-pinyin-simp-master/pinyin_simp.dict.yaml', 'deps/ice/base.dict.yaml',
             'src/poetry.tsv', 'src/extra.tsv', 'src/school_words.tsv', 'src/modern.tsv', 'src/idioms.tsv'):
    before = len(words)
    # Keep the existing readings and ranking of known words. Rare idioms
    # supplement the dictionary without overriding everyday expressions.
    idioms = path == 'src/idioms.tsv'
    if idioms:
        known = {word for word,_ in words}
    for row in (root/path).read_text('utf8').splitlines():
        if row.startswith('#') or row.count('\t') != 2: continue
        word, code, n = row.split('\t')
        if not n.isdigit() or not re.fullmatch('[a-z]+( [a-z]+)*', code): continue
        if idioms and word in known: continue
        weight = int(n)
        if path.startswith('deps/ice'):
            # Keep ordinary vocabulary and longer phrases. Discard low-frequency homophones.
            if (weight < 40 and len(word)<=3) or len(word)>18: continue
            weight = max(1, round(weight ** .78 / 3))
        k = word, code
        words[k] = max(words.get(k,0),weight)
        if idioms and '谁' in word:
            # Both colloquial shei and literary shui are standard readings.
            alias = ' '.join('shei' if ch=='谁' else py for ch,py in zip(word,code.split()))
            words[word,alias] = weight
    print(path, '+'+str(len(words)-before))
with (root/'dist-v0310/data/luna_local.dict.yaml').open('w',encoding='utf-8',newline='\n') as out:
    out.write("""# Luna 0.2: modified Rime pinyin-simp + filtered rime-ice base + poetry + modern phrases + Chinese Xinhua idioms. See licenses/.
---
name: luna_local
version: "0.3.0"
sort: by_weight
...
""")
    for (word,code),weight in words.items():
        out.write(f'{word}\t{code}\t{weight}\n')
print('total',len(words))
