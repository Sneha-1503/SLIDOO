"use strict";
const {WEEK,monday,standings}=require("./rules");
module.exports=function service(db) {
 const profiles=db.collection("leagueProfiles");
 const groups=db.collection("leagueGroups");
 const scores=week=>db.collection("weeklyLeaderboards/"+week+"/starLeaderboard");
 function distinct(payload,week) {
  let book;
  try {book=JSON.parse(payload).leaderboard;}catch{return 0;}
  if(book?.week!==new Date(week).toISOString().slice(0,10)||!Array.isArray(book.weekly)) return 0;
  return book.weekly.slice(0,120).filter(r=>r?.lp>0 && [1,2,3].includes(r.stars)).length;
 }
 const evidence=(uid,week)=>profiles.doc(uid).collection("eligibility").doc(String(week));
 async function record(uid,ms,payload){
  const week=monday(ms),solved=distinct(payload,week);
  if(!solved) return;
  const ref=evidence(uid,week);
  await db.runTransaction(async tx=>{
   const previous=await tx.get(ref);
   if((previous.get("solved")||0)<solved) tx.set(ref,{solved});
  });
 }
 async function board(tx,group) {
  const docs=await tx.getAll(...group.members.map(uid=>scores(group.week).doc(uid)));
  const proofs=await tx.getAll(...group.members.map(uid=>evidence(uid,group.week)));
  return standings(docs.map((d,i)=>{
   if(!d.exists) throw Error("Missing weekly score");
   return {...d.data(),uid:d.id,solved:Math.min(d.get("stars"),proofs[i].get("solved")||0)};
  }),group.tier);
 }
 async function settle(ref,now) {
  return db.runTransaction(async tx=>{
   const group=(await tx.get(ref)).data();
   if(!group || group.closed || group.end>now) return;
   const rows=await board(tx,group);
   const players=await tx.getAll(...rows.map(row=>profiles.doc(row.uid)));
   for(const [i,p] of players.entries()){
    const r=rows[i], profile=p.data();
    if(profile.group!==ref.id) throw Error("Group changed before settlement");
    tx.update(p.ref,{tier:r.next,highest:Math.max(profile.highest||0,r.next),
     best:Math.min(profile.best||31,r.rank),podiums:(profile.podiums||0)+(r.rank<=3?1:0),
     promotions:(profile.promotions||0)+(r.next>group.tier?1:0),group:null});
    tx.create(p.ref.collection("results").doc(String(group.week)),{
     week:group.week,tier:group.tier,next:r.next,lp:r.lp,rank:r.rank,solved:r.solved,
     coins:r.coins,swap:r.swap,hint:r.hint,undo:r.undo,pending:true
    });
   }
   tx.update(ref,{closed:true,end:null});
  });
 }
 async function enroll(uid,week,now) {
  if(week!==monday(now)) return;
  const user=profiles.doc(uid);
  const existing=(await user.get()).data();
  if(existing?.group && existing.week<week) await settle(groups.doc(existing.group),now);
  if(existing?.week===week) return;
  const saved=await db.doc("playerSaves/"+uid).get();
  if(saved.exists && saved.get("updatedAt")?.toMillis()>=week)
   await record(uid,saved.get("updatedAt").toMillis(),saved.get("payload"));
  await db.runTransaction(async tx=>{
   const p=(await tx.get(user)).data()||{};
   if(p.week>=week || p.group) return;
   const score=await tx.get(scores(week).doc(uid));
   if(!score.exists || !(score.get("lp")>0)) return;
   const tier=p.tier||0, key=week+"-"+tier;
   const pool=db.collection("leaguePools").doc(key);
   const idx=(await tx.get(pool)).get("index")||0;
   const ref=groups.doc(key+"-"+idx);
   const members=(await tx.get(ref)).get("members")||[];
   if(members.length>=30) throw Error("Full group");
   members.push(uid);
   tx.set(ref,{week,tier,members,closed:false,end:week+WEEK});
   if(members.length===30) tx.set(pool,{index:idx+1});
   tx.set(user,{tier,week,group:ref.id},{merge:true});
  });
 }
 async function claim(uid,week) {
  const user=profiles.doc(uid),ref=user.collection("results").doc(String(week));
  await db.runTransaction(async tx=>{
   const [p,result]=await tx.getAll(user,ref);
   if(!result.exists) throw Error("No such result");
   if(!result.get("pending")) return;
   const totals=p.get("totals")||{};
   for(const field of ["coins","swap","hint","undo"])
    totals[field]=(totals[field]||0)+result.get(field);
   tx.update(user,{totals});
   tx.update(ref,{pending:false,claimedAt:new Date()});
  });
 }
 async function read(uid,now,full=true) {
  const week=monday(now), user=profiles.doc(uid);
  await enroll(uid,week,now);
  return db.runTransaction(async tx=>{
   const profile=(await tx.get(user)).data()||{};
   const pending=await tx.get(user.collection("results").where("pending","==",true).limit(1));
   const joined=(await tx.get(db.doc("starLeaderboard/"+uid))).exists;
   const group=profile.group && (await tx.get(groups.doc(profile.group))).data();
   const rows=group && full?await board(tx,group):[];
   return {state:"ok",joined,now,end:week+WEEK,tier:profile.tier||0,highest:profile.highest||0,
    best:profile.best||0,promotions:profile.promotions||0,podiums:profile.podiums||0,
    totals:profile.totals||{},pending:pending.docs[0]?.data()||null,
    rows:rows.map(r=>({mine:r.uid===uid,name:r.name,avatar:r.avatar,rank:r.rank,lp:r.lp,zone:r.zone,solved:r.solved}))};
  });
 }
 async function closeDue(now){
  // A separate transaction per group makes retries safe after partial failures.
  for(;;){
   const due=await groups.where("end",">=",0).where("end","<=",now).limit(40).get();
   if(due.empty) break;
   for(const doc of due.docs) await settle(doc.ref,now);
  }
 }
 return {enroll,read,claim,closeDue,record};
};
