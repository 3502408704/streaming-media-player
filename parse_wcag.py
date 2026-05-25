import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\wcag22.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

# Remove scripts and styles
text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)

# Extract sections structure
sections = re.findall(r'<section[^>]*id="([^"]*)"[^>]*>.*?<h[1-6][^>]*>(.*?)</h[1-6]>', text, re.DOTALL)
print("=== WCAG 2.2 Structure ===")
for sid, stitle in sections[:40]:
    title_text = re.sub(r'<[^>]+>', '', stitle).strip()
    if title_text:
        print(f'  [{sid}] {title_text[:120]}')

# Also find the principles
text_clean = re.sub(r'<[^>]+>', ' ', text)
text_clean = html.unescape(text_clean)
text_clean = re.sub(r'\s+', ' ', text_clean).strip()

print("\n\n=== First 2000 chars ===")
print(text_clean[:2000])
