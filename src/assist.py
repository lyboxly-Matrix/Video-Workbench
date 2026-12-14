"""One visible Edge profile per site. No publish clicks, no login extraction."""
import json,sys,time,os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

sites=['creator.douyin.com','creator.xiaohongshu.com','channels.weixin.qq.com','cp.kuaishou.com']
paths=['/creator-micro/content/','/publish/','/platform/post/','/article/publish/']
def allowed(url,i):
    u=urlparse(url)
    return u.scheme=='https' and u.hostname==sites[i] and u.path.startswith(paths[i])
def frames(p,i):
    if allowed(p.url,i):
        for fr in p.frames:
            if urlparse(fr.url).hostname==sites[i] and fr.url.startswith('https://'):
                yield fr
def upload_field(p,i):
    for fr in frames(p,i):
        for field in fr.locator('input[type=file]').all():
            accept=(field.get_attribute('accept',timeout=900) or '').lower()
            if not any(x in accept for x in ('video','.mp4','.mov')):continue
            if field.is_disabled(timeout=900) or field.evaluate('x=>!!x.files.length'):continue
            return field
def fill(p,i,selectors,s):
    for fr in frames(p,i):
        for selector in selectors:
            loc=fr.locator(selector)
            if loc.count()!=1 or not loc.is_visible():continue
            old=loc.evaluate('x=>x.value ?? x.innerText')
            if old.strip():return False
            loc.fill(s,timeout=2500)
            return loc.evaluate('x=>x.value ?? x.innerText').strip()==s.strip()
    return False
def prepare(page,i,path,title,body,report,wait=210):
    end=time.monotonic()+wait
    report('如需登录请扫码，并进入视频发布页')
    while time.monotonic()<end and not page.is_closed():
        try:field=upload_field(page,i)
        except Exception:field=None
        if field is not None:
            if not allowed(page.url,i):return False
            report('正在选择视频，请勿重复上传')
            field.set_input_files(path,timeout=10000)
            report('已选择视频，等待编辑区')
            break
        page.wait_for_timeout(750)
    else:report('未选视频，请手动上传');return False
    if i==3 or not body:body=(title+'\n'+body).strip()
    t=not title or i==3
    b=not body
    end=time.monotonic()+min(wait,100)
    while time.monotonic()<end and not page.is_closed():
        if not t:t=fill(page,i,['input[placeholder*="标题"]','textarea[placeholder*="标题"]'],title)
        if not b:b=fill(page,i,['.ProseMirror[contenteditable=true]','.input-editor[contenteditable=true]','[contenteditable=true][data-placeholder*="描述"]','textarea[placeholder*="描述"]','textarea[placeholder*="简介"]','div[contenteditable=true]'],body)
        if t and b:
            report('已填入，请核对上传进度与文案');return True
        page.wait_for_timeout(1100)
    report('请核对视频并手动补全文案')
    return False
def run():
    sys.stdout.reconfigure(encoding="utf-8")
    def out(s):print(s,flush=True)
    d=json.loads(sys.stdin.buffer.readline().decode('utf-8-sig'))
    i=d['site']
    if not allowed(d['url'],i) or not Path(d['file']).is_file():raise ValueError()
    with sync_playwright() as pl:
        ctx=pl.chromium.launch_persistent_context(str(Path(sys.argv[1])/sites[i]),channel='msedge',headless=False,no_viewport=True)
        try:
            page=ctx.pages[0] if ctx.pages else ctx.new_page()
            try:
                page.goto(d['url'],wait_until='domcontentloaded',timeout=50000)
                prepare(page,i,d['file'],d['title'],d['body'],out)
            except Exception:out('自动准备中断，请在网页核对后操作')
            while ctx.pages:
                try:ctx.pages[0].wait_for_timeout(800)
                except Exception:break
        finally:
            try:ctx.close()
            except Exception:pass
if __name__=='__main__':
    try:run()
    except Exception:
        print('请检查 Edge、Playwright 或浏览器占用',flush=True)
        sys.exit(1)

