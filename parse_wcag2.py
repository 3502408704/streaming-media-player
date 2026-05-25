import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\wcag22.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

# Remove scripts and styles
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)

# Get remaining structure
sections = re.findall(r'<section[^>]*id="([^"]*)"[^>]*>.*?<h[1-6][^>]*>(.*?)</h[1-6]>', text, re.DOTALL)
for sid, stitle in sections[35:]:
    title_text = re.sub(r'<[^>]+>', '', stitle).strip()
    if title_text:
        print(f'  [{sid}] {title_text[:120]}')
