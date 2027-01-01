import io

p = 'uistructure.md'
with io.open(p, encoding='utf-8') as f:
    lines = f.read().split('\n')

i = 475
s = lines[i]
add = ('; eigene geänderte Dateien (Fassung/Prüfsumme, MYS-12-18): '
       '`beitrag.html` `1762aacfea534ee650ce3652f9a400748937ad93ea23d5ae7796a56ee195141a`, '
       '`beitrag.js` `77fbe9a289569ff52069c20d59d2ca9fc687143181eba8259861f55def0f52bf`, '
       '`termine.html` `486940c4b24e5ac8356f9a25b86c5205e9fab37f0adb955a47f8c4825283e9af`, '
       '`sw.js` Fassung `v19` `005c6453413030dc716377174d9de9d5118b75d5ec57b5f31c2fe93159201e85`')
marker = ' | — |'
idx = s.rfind(marker)
assert idx != -1, 'Marker nicht gefunden'
s = s[:idx] + add + s[idx:]
lines[i] = s
with io.open(p, 'w', encoding='utf-8') as f:
    f.write('\n'.join(lines))
print('ok')
