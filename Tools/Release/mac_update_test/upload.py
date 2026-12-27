# Puts the Mac zip on a hidden draft release and pushes the one-file test branch (GitHub's Mac runs it)
import json,os,subprocess,sys,urllib.request
sys.path.insert(0,'C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/Bugs'); import bugs
here=os.path.dirname(os.path.abspath(__file__)); zips=sys.argv[1:]
rels=bugs.gh('GET',f'/repos/{bugs.REPO}/releases?per_page=10')
for r in rels:
    if r['draft'] and r['tag_name']=='mac-update-test': bugs.gh('DELETE',f"/repos/{bugs.REPO}/releases/{r['id']}"); print('old test draft deleted')
rel=bugs.gh('POST',f'/repos/{bugs.REPO}/releases',{'tag_name':'mac-update-test','name':'Mac update test (not a release)','draft':True,'prerelease':True})
assert rel['draft']
from concurrent.futures import ThreadPoolExecutor
def up(z):
    name,path=z.split('=',1); f=open(path,'rb')
    q=urllib.request.Request(rel['upload_url'].split('{')[0]+'?name='+name,method='POST',data=f,headers={'Authorization':'Bearer '+bugs.gh_token(),'Content-Type':'application/zip','Content-Length':str(os.path.getsize(path)),'User-Agent':'protobot-release'})
    a=json.loads(urllib.request.urlopen(q,timeout=3000).read()); return name,a['size'],a.get('digest')
with ThreadPoolExecutor(2) as ex: [print(*r) for r in ex.map(up,zips)]
