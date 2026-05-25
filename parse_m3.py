import re
import html

path = r'C:\Users\35024\Documents\流媒体播放。\m3_accessibility.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

# Look for key sections
# Check for any plain text content
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
text = re.sub(r'<[^>]+>', ' ', text)
text = html.unescape(text)
text = re.sub(r'\s+', ' ', text).strip()

# Find sections that discuss accessibility
pos = text.lower().find('accessibility')
if pos >= 0:
    print('=== Content around "accessibility" ===')
    print(text[max(0,pos-200):pos+1000])
    print()
else:
    print('No "accessibility" found in main content')

# Find key terms
for term in ['Material Design', 'accessible', 'color contrast', 'touch target', 'type scale']:
    pos = text.lower().find(term.lower())
    if pos >= 0:
        print(f'Found "{term}" at position {pos}')
