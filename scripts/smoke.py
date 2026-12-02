import json, urllib.request, urllib.error, time
base='http://localhost:8080/api/'
def call(path, body=None, expected=200):
    req=urllib.request.Request(base+path, data=None if body is None else json.dumps(body).encode(), headers={'Content-Type':'application/json'})
    try:
        with urllib.request.urlopen(req,timeout=10) as r: status=r.status; data=json.load(r)
    except urllib.error.HTTPError as e: status=e.code; data=json.load(e)
    assert status==expected,(path,status,data)
    return data
for i in range(90):
    try: call('health'); break
    except Exception: time.sleep(2)
else: raise RuntimeError('App not ready')
def tenant(): return next(t for t in call('tenants') if t['id']=='north')
if tenant()['version']==2: call('tenants/north/rollback',{})
before=tenant()['proposals']
for failure in ['smtp','database','config']:
    call('tenants/north/upgrade',{'failure':failure},409)
    assert tenant()['version']==1 and tenant()['proposals']==before
call('tenants/north/upgrade',{'failure':None})
assert tenant()['version']==2 and tenant()['proposals']==before
call('tenants/north/upgrade',{'failure':None},409)
call('tenants/north/rollback',{})
assert tenant()['version']==1
assert any(x['level']=='ERROR' for x in call('logs'))
print('Smoke tests passed')
