import re, html

paths = [
    (r'C:\Users\35024\Documents\流媒体播放。\google_a11y.html', "Google Accessibility"),
]

for path, name in paths:
    with open(path, 'r', encoding='utf-8', errors='replace') as f:
        content = f.read()
    
    title = re.search(r'<title>(.*?)</title>', content)
    if title: print(f'\n=== {name} ===')
    print(f'Title: {title.group(1) if title else "N/A"}')
    
    desc = re.search(r'<meta[^>]*name="description"[^>]*content="(.*?)"', content)
    if desc: print(f'Desc: {desc.group(1)[:200]}')
    
    text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
    text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
    text = re.sub(r'<[^>]+>', ' ', text)
    text = html.unescape(text)
    text = re.sub(r'\s+', ' ', text).strip()
    
    print(f'Clean text length: {len(text)} chars')
    print(text[:2000])
