import re, html

pages = {
    r'C:\Users\35024\Documents\流媒体播放。\android_a11y_compose_cn.html': "Accessible App (CN)",
}

for path, name in pages.items():
    with open(path, 'r', encoding='utf-8', errors='replace') as f:
        content = f.read()
    
    print(f'\n=== {name} ===')
    
    title = re.search(r'<title>(.*?)</title>', content)
    if title: print(f'Title: {title.group(1)}')
    
    # Remove scripts and styles
    text = re.sub(r'<script[^>]*>.*?</script>', '', content, flags=re.DOTALL)
    text = re.sub(r'<style[^>]*>.*?</style>', '', text, flags=re.DOTALL)
    text = re.sub(r'<[^>]+>', '\n', text)
    text = html.unescape(text)
    
    # Get substantive lines
    lines = [l.strip() for l in text.split('\n') if len(l.strip()) > 20 and not any(x in l for x in ['http', '//', '/*', '.js', '.css', '{', '}', '<', 'xmlns', 'www.w3'])]
    
    # Print only the actual content (skip navigation)
    content_started = False
    for line in lines:
        if 'Android 无障碍功能' in line or 'Make apps' in line or 'build' in line.lower() and 'accessible' in line.lower():
            content_started = True
        if content_started and len(line) > 25:
            print(line[:200])
            if '许可' in line or '最后更新' in line:
                break
