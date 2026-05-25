import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\android_a11y_principles_cn.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

# Remove scripts and styles
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
text = re.sub(r'<[^>]+>', '\n', text)
text = html.unescape(text)

# Extract meaningful paragraphs (lines with Chinese or English content)
lines = [l.strip() for l in text.split('\n') if len(l.strip()) > 15 and not any(x in l for x in ['http', '//', '/*', '.js', '.css', '{', '}', '<'])]
print('\n'.join(lines[:300]))
