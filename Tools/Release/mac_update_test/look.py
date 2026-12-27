import sys,time,urllib.request,re,os,io,zipfile
sys.path.insert(0,'C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/Bugs'); import bugs
here=os.path.dirname(os.path.abspath(__file__)); end=time.time()+int(sys.argv[1])
while True:
    run=bugs.gh('GET',f'/repos/{bugs.REPO}/actions/runs?branch=mac-update-test&per_page=1')['workflow_runs'][0]
    job=bugs.gh('GET',f"/repos/{bugs.REPO}/actions/runs/{run['id']}/jobs")['jobs'][0]
    if run['status']=='completed' or time.time()>end: break
    time.sleep(6)
print(run['status'],run['conclusion']); [print(' ',s['name'],s['conclusion'] or s['status']) for s in job['steps'][1:9]]
if run['status']!='completed': sys.exit()
class NoAuth(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,req,fp,code,msg,h,url): return urllib.request.Request(url,headers={'User-Agent':'protobot-release'})
def get(path): return urllib.request.build_opener(NoAuth).open(urllib.request.Request('https://api.github.com'+path,headers={'Authorization':'Bearer '+bugs.gh_token(),'User-Agent':'protobot-release'}),timeout=120).read()
log=get(f"/repos/{bugs.REPO}/actions/jobs/{job['id']}/logs").decode('utf-8','replace')
i=log.find('Get the app as players get it'); show=[re.sub(r'^\S+Z ','',l) for l in log[max(i,0):].splitlines()]
print('\n'.join(l[:230] for l in show if not l.startswith(('##[endgroup]','shell:','env:','  GH_TOKEN','  APP','  LOGS','\x1b[36;1m'))) [:9000])
arts=bugs.gh('GET',f"/repos/{bugs.REPO}/actions/runs/{run['id']}/artifacts")['artifacts']
if arts:
    out=here+'/out'; os.makedirs(out,exist_ok=True)
    z=zipfile.ZipFile(io.BytesIO(get(f"/repos/{bugs.REPO}/actions/artifacts/{arts[0]['id']}/zip")))
    for n in z.namelist():
        if os.path.basename(n)==n: open(os.path.join(out,n),'wb').write(z.read(n))
    print(z.namelist())
