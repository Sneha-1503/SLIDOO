import subprocess as sp, json,time,base64,socket,urllib.request as http,urllib.error
from pathlib import Path
pid='demo-slidoo-lp'
def free():
 with socket.socket() as s:
  s.bind(('127.0.0.1',0))
  return s.getsockname()[1]
port=free()
root='projects/'+pid+'/databases/(default)/documents'
url='http://127.0.0.1:'+str(port)+'/v1/'+root
def call(path,data,user,expect=200):
 def enc(value):return base64.urlsafe_b64encode(json.dumps(value).encode()).decode().rstrip('=')
 now=int(time.time())
 # Local Firestore emulator mock authentication.
 token=enc(dict(alg='none',typ='JWT'))+'.'+enc(dict(sub=user,user_id=user,iat=now,exp=now+3600,auth_time=now,aud=pid,iss='https://securetoken.google.com/'+pid,firebase=dict(sign_in_provider='google.com')))+'.'
 req=http.Request(url+path,json.dumps(data).encode(),{'Content-Type':'application/json','Authorization':'Bearer '+token})
 try:
  with http.urlopen(req,timeout=55) as r: status=r.status; body=r.read()
 except urllib.error.HTTPError as e: status=e.code;body=e.read()
 assert status==expect,(user,path,status,body[:600])
 return json.loads(body)
def write(user,lp=80,stars=3,moves=10,ms=10000,folder='',uid=None):
 f=dict(lp=lp,stars=stars,moves=moves,millis=ms,avatar=1)
 fields={k:{'integerValue':str(v)} for k,v in f.items()}
 fields['name']={'stringValue':user}
 return dict(update=dict(name=root+'/'+folder+'starLeaderboard/'+(uid or user),fields=fields),updateTransforms=[dict(fieldPath='achievedAt',setToServerValue='REQUEST_TIME')])
def check():
 monday=(int(time.time())//86400-4)//7*604800000+345600000
 w='weeklyLeaderboards/'+str(monday)+'/'
 legacy=write('a')
 del legacy['updateTransforms']
 for field in ['lp','moves','millis']:del legacy['update']['fields'][field]
 call(':commit',dict(writes=[legacy]),'a')
 call(':commit',dict(writes=[write('a'),write('a',folder=w)]),'a')
 call(':commit',dict(writes=[legacy]),'a',403)
 call(':commit',dict(writes=[write('a')]),'a',403)
 call(':commit',dict(writes=[write('a',lp=75)]),'a',403)
 call(':commit',dict(writes=[write('a',lp=16815)]),'a',403)
 call(':commit',dict(writes=[write('a',folder='weeklyLeaderboards/'+str(monday-604800000)+'/')]),'a',403)
 call(':commit',dict(writes=[write('b',uid='a',lp=90)]),'b',403)
 for user,lp,stars,moves,ms in [('b',80,3,10,10000),('c',80,3,10,9000),('d',80,3,9,19000),('e',80,4,20,20000),('f',100,2,20,30000)]:
  call(':commit',dict(writes=[write(user,lp,stars,moves,ms)]),user)
 fields=json.load(open('firestore.indexes.json'))['indexes'][0]['fields']
 q={'from':[dict(collectionId='starLeaderboard')],'orderBy':[dict(field=dict(fieldPath=f['fieldPath']),direction=f['order']) for f in fields]}
 rows=call(':runQuery',dict(structuredQuery=dict(q,limit=15)),'a')
 order=''.join(r['document']['name'].split('/')[-1] for r in rows)
 assert order=='fedcab',order
 end=dict(values=[rows[4]['document']['fields'][f['fieldPath']] for f in fields],before=True)
 a=call(':runAggregationQuery',dict(structuredAggregationQuery=dict(structuredQuery=dict(q,endAt=end),aggregations=[dict(alias='higher',count={})])),'a')
 assert int(a[0]['result']['aggregateFields']['higher']['integerValue'])==4,a
 print('Firestore LP checks passed: atomic week + global, denials, order, personal rank')
# Run from the project root with the standalone emulator JAR in RecoveryEvidence.
with open('RecoveryEvidence/lp-emulator.log' ,'w') as log:
 proc=sp.Popen(['java','-jar','RecoveryEvidence/cloud-firestore-emulator-v1.19.8.jar','--host','127.0.0.1','--port',str(port),'--websocket_port',str(free()),'--project_id',pid,'--rules','firestore.rules'],creationflags=getattr(sp,"CREATE_NO_WINDOW",0),stdout=log,stderr=sp.STDOUT)
 try:
  for _ in range(95):
   if proc.poll()!=None: raise Exception('Emulator failed to start')
   try: socket.create_connection(('127.0.0.1',port),.2).close();break
   except OSError:time.sleep(.2)
  check()
 finally:
  proc.terminate();proc.wait(timeout=8)


