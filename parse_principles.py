import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\android_a11y_principles_cn.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

title = re.search(r'<title>(.*?)</title>', content)
if title: print(f'Title: {title.group(1)}')

desc = re.search(r'<meta[^>]*name="description"[^>]*content="(.*?)"', content)
if desc: print(f'Desc: {desc.group(1)[:200]}')

# Remove scripts and styles
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
text = re.sub(r'<[^>]+>', '\n', text)
text = html.unescape(text)

# Get meaningful lines
lines = [l.strip() for l in text.split('\n') if len(l.strip()) > 20 and not l.strip().startswith('http') and not l.strip().startswith('//')]
content_text = '\n'.join(lines[:200])

print(f'Clean lines: {len(lines)}')
print('\n=== Content ===')
print(content_text[:5000])
