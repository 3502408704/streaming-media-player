import re, html

path = r'C:\Users\35024\Documents\流媒体播放。\android_a11y_testing_cn.html'
with open(path, 'r', encoding='utf-8', errors='replace') as f:
    content = f.read()

title = re.search(r'<title>(.*?)</title>', content)
print(f'Title: {title.group(1) if title else "N/A"}')

desc = re.search(r'<meta[^>]*name="description"[^>]*content="(.*?)"', content)
if desc: print(f'Desc: {desc.group(1)[:200]}')

text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
text = re.sub(r'<[^>]+>', '\n', text)
text = html.unescape(text)

lines = [l.strip() for l in text.split('\n') if len(l.strip()) > 25 and not any(x in l for x in ['http://', 'https://', '//', '/*', '.js', '.css', '{', '}', '<', 'xmlns', 'www.w3', 'googletag'])]

# Find meaningful sections
content_lines = []
in_content = False
for line in lines:
    if any(word in line for word in ['测试', 'Accessibility', 'Scanner', 'Espresso', '工具', '检查', '自动化']):
        in_content = True
    if in_content:
        content_lines.append(line)
        if len(content_lines) > 80:
            break

print('\n=== Content ===')
print('\n'.join(content_lines))
