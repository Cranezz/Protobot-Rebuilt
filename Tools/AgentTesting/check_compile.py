"""Compiles the app's scripts of THIS checkout (a git worktree too) with Unity's own compiler, without opening Unity:
    python -I Tools/AgentTesting/check_compile.py
Uses the references and settings of the last compile in the main checkout (C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Library).
It only finds compile errors: nothing is run. Exit code 1 and the errors when there are any."""
import glob, os, subprocess, sys, tempfile
MAIN = 'C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2'
DATA = 'C:/Program Files/Unity/Hub/Editor/6000.3.21f1/Editor/Data'
HERE = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')).replace('\\', '/')

def newest(pattern):
    found = glob.glob(pattern)
    return max(found, key=os.path.getmtime) if found else None

def first(*patterns):
    for p in patterns:
        if (f := newest(p)): return f
    sys.exit('not found: ' + ' or '.join(patterns))

dotnet = first(DATA + '/NetCoreRuntime/dotnet.exe', DATA + '/*/dotnet.exe')
csc = first(DATA + '/DotNetSdkRoslyn/csc.dll', DATA + '/**/csc.dll')
out = tempfile.mkdtemp(prefix='protobot_check_')
made, failed = {}, False
for name in ('Protobot.Runtime', 'Assembly-CSharp', 'Protobot.Editor', 'Assembly-CSharp-Editor'):
    rsp = newest(f'{MAIN}/Library/Bee/artifacts/*.dag/{name}.rsp')
    if not rsp: continue
    lines, folders = [], set()
    for line in open(rsp, encoding='utf-8-sig').read().splitlines():
        bare = line.strip().strip('"')
        if bare.endswith('.cs') and not bare.startswith(('/', '-')):
            if bare.startswith('Assets/'): folders.add(bare); continue
            lines.append(f'"{MAIN}/{bare}"' if not os.path.isabs(bare) else line); continue
        if bare.startswith(('/out:', '-out:', '/refout:', '-refout:', '/doc:', '-doc:')): continue
        for flag in ('/reference:', '-reference:', '/r:', '-r:', '/analyzer:', '-analyzer:', '/additionalfile:', '-additionalfile:', '/ruleset:', '-ruleset:', '/analyzerconfig:', '-analyzerconfig:'):
            if bare.startswith(flag):
                path = bare[len(flag):].strip('"')
                base = os.path.basename(path).replace('.ref.dll', '.dll')
                if base in made: path = made[base]
                elif not os.path.isabs(path): path = f'{MAIN}/{path}'
                line = f'{flag}"{path}"'
        lines.append(line)
    # The scripts as they are in this checkout: what the assembly had, minus deleted ones, plus new ones beside them.
    files = {f for f in folders if os.path.exists(f'{HERE}/{f}')}
    known = {}
    for f in folders: known.setdefault(os.path.dirname(f), 0)
    for d in known: files |= {f'{d}/{x}' for x in (os.listdir(f'{HERE}/{d}') if os.path.isdir(f'{HERE}/{d}') else []) if x.endswith('.cs')}
    if name == 'Assembly-CSharp':   # new folders of scripts
        for root, dirs, names in os.walk(f'{HERE}/Assets/ProtobotRebuilt/Scripts'):
            if 'Editor' in root.replace('\\', '/').split('/') or any(x.endswith('.asmdef') for x in names): dirs[:] = []; continue
            rel = os.path.relpath(root, HERE).replace('\\', '/')
            files |= {f'{rel}/{x}' for x in names if x.endswith('.cs')}
    dll = f'{out}/{name}.dll'
    lines += [f'/out:"{dll}"'] + [f'"{HERE}/{f}"' for f in sorted(files)]
    mine = f'{out}/{name}.rsp'
    open(mine, 'w', encoding='utf-8').write('\n'.join(lines))
    done = subprocess.run([dotnet, csc, '/noconfig', '/nostdlib', '@' + mine], cwd=MAIN, capture_output=True, text=True, encoding='utf-8', errors='replace')
    errors = sorted({l for l in done.stdout.splitlines() if ': error ' in l or l.startswith('error ')})
    print(f'{name}: {len(files)} scripts, ' + ('ok' if done.returncode == 0 else f'{len(errors)} errors'))
    print('\n'.join(e.replace(HERE + '/', '').replace(HERE.replace('/', '\\') + '\\', '') for e in errors[:40]), end='\n' if errors else '')
    if done.returncode: 
        failed = True
        if not errors: print(done.stdout[-1500:], done.stderr[-1500:])
        break
    made[f'{name}.dll'] = dll
sys.exit(1 if failed else 0)
