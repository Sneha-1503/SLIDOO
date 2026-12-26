const test=require("node:test"), assert=require("node:assert/strict");
const {monday,WEEK,standings,prize}=require("../rules");
const week=monday(1770000000000);
test("six leagues, all ranks, UTC reset and proportional groups",()=>{
 assert.equal(monday(week-1),week-WEEK);
 assert.equal(new Date(week).getUTCDay(),1);
 for(let tier=0;tier<6;tier++){
  for(let n=1;n<=30;n++){
   const rows=standings(Array.from({length:n},(_,i)=>({uid:String(i),lp:1+i,solved:3})),tier);
   assert.equal(rows[0].lp,n);
   for(const row of rows){
    assert.ok(row.next>=0 && row.next<6 && row.coins>0);
    if(n===30)assert.equal(row.next,Math.max(0,Math.min(5,tier+(row.rank<=5?1:row.rank>25?-1:0))));
   }
  }
 }
 assert.deepEqual(prize(5,1),{coins:500,swap:1,hint:2,undo:2});
 const a={lp:40,stars:3,moves:4,millis:5000,achievedAt:{seconds:0,nanoseconds:1},solved:2};
 const r=standings([{...a,uid:"b"},{...a,uid:"a"},{...a,uid:"c",moves:5}],2);
 assert.equal(r[0].uid,"a");assert.equal(r[0].coins,0);assert.equal(r[0].next,2);
});
test("Firestore transactions, rollover, dropped claim response and delayed login",
 {skip:!process.env.FIRESTORE_EMULATOR_HOST},async()=>{
 const {initializeApp,deleteApp}=require("firebase-admin/app");
 const app=initializeApp({projectId:"demo-slidoo-league"});
 const db=require("firebase-admin/firestore").getFirestore(app);
 const svc=require("../service")(db);
 try{
  const payload=JSON.stringify({leaderboard:{week:new Date(week).toISOString().slice(0,10),weekly:Array(3).fill({stars:1,lp:20})}});
  const seed=async(uid,w,lp)=>{
   const score={name:uid,avatar:0,lp,stars:3,moves:20,millis:4000,achievedAt:new Date()};
   await db.doc("starLeaderboard/"+uid).set(score);
   await db.doc("weeklyLeaderboards/"+w+"/starLeaderboard/"+uid).set(score);
   await svc.enroll(uid,w,w+1);
  };
  for(let i=0;i<31;i++)await seed("p"+i,week,500-i);
  await svc.record("p0",week+1,payload);
  await svc.record("p0",week+2,payload.replace('"stars":1','"stars":0'));
  const first=await svc.read("p0",week+2);
  assert.equal(first.rows.length,30);assert.equal(first.rows[0].solved,3);
  assert.equal((await svc.read("p30",week+4)).rows.length,1);
  await Promise.all([svc.closeDue(week+WEEK),svc.closeDue(week+WEEK)]);
  const result=await svc.read("p0",week+WEEK);
  assert.equal(result.tier,1);assert.equal(result.pending.coins,150);
  assert.equal((await svc.read("p1",week+WEEK)).pending.coins,0);
  await seed("p0",week+WEEK,120);
  await Promise.all([svc.claim("p0",week),svc.claim("p0",week)]);
  await svc.claim("p0",week);
  const claimed=await svc.read("p0",week+WEEK);
  assert.equal(claimed.pending,null);assert.equal(claimed.totals.coins,150);assert.equal(claimed.rows.length,1);
  assert.equal((await svc.read("p0",week+3*WEEK)).pending.week,week+WEEK);
 } finally {await deleteApp(app);}
});
