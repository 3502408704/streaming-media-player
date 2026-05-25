import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\material_access.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

# Check title
m = re.search(r'<title>(.*?)</title>', content)
if m: print(f'Title: {m.group(1)}')

# Remove scripts and styles
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
text = re.sub(r'<[^>]+>', ' ', text)
text = html.unescape(text)
text = re.sub(r'\s+', ' ', text).strip()

# Search for accessibility content
pos = text.lower().find('accessibility')
if pos >= 0:
    print('\n=== Content around "accessibility" ===')
    print(text[max(0,pos-100):pos+1500])
else:
    print('\nNo accessibility text found in static HTML (likely JS-rendered)')
    # Check for key page elements
    for pat in [r'class="[^"]*access[^"]*"', r'id="[^"]*access[^"]*"', r'href="[^"]*access[^"]*"']:
        matches = re.findall(pat, text[:5000])
        if matches:
            for m in matches[:5]:
                print(f'  Found: {m}')
