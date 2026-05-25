import re
path = r'C:\Users\35024\Documents\流媒体播放。\m3_accessibility.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()
# Find all links on the page
links = re.findall(r'href="(.*?)"', content)
access_links = [l for l in links if 'access' in l.lower()]
for l in access_links[:20]:
    print(l)
