import re, html

paths = {
    r'C:\Users\35024\Documents\流媒体播放。\android_a11y_cn.html': "Android Accessibility CN",
}

for path, name in paths.items():
    with open(path, 'r', encoding='utf-8', errors='replace') as f:
        content = f.read()
    
    print(f'\n=== {name} ===')
    print(f'Raw HTML size: {len(content)} bytes')
    
    title = re.search(r'<title>(.*?)</title>', content)
    if title: print(f'Title: {title.group(1)}')
    
    desc = re.search(r'<meta[^>]*name="description"[^>]*content="(.*?)"', content)
    if desc: print(f'Desc: {desc.group(1)[:200]}')
    
    # Remove scripts and styles  
    text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
    text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
    text = re.sub(r'<[^>]+>', ' ', text)
    text = html.unescape(text)
    text = re.sub(r'\s+', ' ', text).strip()
    
    print(f'Clean text length: {len(text)} chars')
    print('\n=== First 3000 chars ===')
    print(text[:3000])
