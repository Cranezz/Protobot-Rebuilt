import sys,time,urllib.request,re,os,io,zipfile
sys.path.insert(0,'C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/Bugs'); import bugs
here=os.path.dirname(os.path.abspath(__file__)); end=time.time()+int(sys.argv[1])
while True:   # until every machine is done, one failed, or the time is up
    run=bugs.gh('GET',f'/repos/{bugs.REPO}/actions/runs?branch=mac-update-test&per_page=1')['workflow_runs'][0]
    jobs=bugs.gh('GET',f"/repos/{bugs.REPO}/actions/runs/{run['id']}/jobs")['jobs']
    if all(j['status']=='completed' for j in jobs) or any(j['conclusion']=='failure' for j in jobs) or time.time()>end: break
    time.sleep(15)
class NoAuth(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,req,fp,code,msg,h,url): return urllib.request.Request(url,headers={'User-Agent':'protobot-release'})
def get(path): return urllib.request.build_opener(NoAuth).open(urllib.request.Request('https://api.github.com'+path,headers={'Authorization':'Bearer '+bugs.gh_token(),'User-Agent':'protobot-release'}),timeout=120).read()
for job in jobs:
    print('=====',job['name'],job['status'],job['conclusion'])
    [print('  ',s['name'][:60],s['conclusion'] or s['status']) for s in job['steps'][1:11]]
    if job['status']!='completed' or not job['steps']: continue
    log=get(f"/repos/{bugs.REPO}/actions/jobs/{job['id']}/logs").decode('utf-8','replace')
    open(here+f"/{job['id']}.log",'w',encoding='utf-8').write(log)
    show=[re.sub(r'^\S+Z ','',x) for x in log.splitlines()]
    keep=re.compile(r'ProductVersion|^arm64|^x86_64|SIGNATURE|invalid|In subcomp|Gatekeeper|rejected|accepted|source=|seen after|swapped|identical|^diff|^Only in|Updater\]|V2: |old process|new process|signature ok|whole|Exception|##\[error|last update')
    print('\n'.join(x[:210] for x in show if keep.search(x) and '36;1m' not in x and not x.startswith('##[group]'))[:5000])
for a in bugs.gh('GET',f"/repos/{bugs.REPO}/actions/runs/{run['id']}/artifacts")['artifacts']:
    out=here+'/out/'+a['name']; os.makedirs(out,exist_ok=True)
    z=zipfile.ZipFile(io.BytesIO(get(f"/repos/{bugs.REPO}/actions/artifacts/{a['id']}/zip")))
    for n in z.namelist():
        if os.path.basename(n)==n: open(os.path.join(out,n),'wb').write(z.read(n))
