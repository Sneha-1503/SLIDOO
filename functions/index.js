"use strict";
const {initializeApp}=require("firebase-admin/app");
const {getAuth}=require("firebase-admin/auth");
const {getFirestore}=require("firebase-admin/firestore");
const {onRequest}=require("firebase-functions/v2/https");
const {onDocumentCreated,onDocumentWritten}=require("firebase-functions/v2/firestore");
const {onSchedule}=require("firebase-functions/v2/scheduler");
initializeApp();
const service=require("./service")(getFirestore());
exports.leagueEntry=onDocumentCreated({document:"weeklyLeaderboards/{week}/starLeaderboard/{uid}",retry:true},
 event=>service.enroll(event.params.uid,Number(event.params.week),Date.now()));
exports.leagueEligibility=onDocumentWritten({document:"playerSaves/{uid}",retry:true},event=>{
 const d=event.data.after;
 if(d.exists) return service.record(event.params.uid,d.updateTime.toMillis(),d.get("payload"));
});
exports.leagueMonday=onSchedule({schedule:"0 0 * * 1",timeZone:"UTC",retryCount:5,timeoutSeconds:540},
 ()=>service.closeDue(Date.now()));
exports.league=onRequest({maxInstances:10},async(req,res)=>{
 res.set("Cache-Control","no-store");
 if(req.method!=="POST") return res.sendStatus(405);
 let uid;
 try { ({uid}=await getAuth().verifyIdToken((req.get("Authorization")||"").replace(/^Bearer /,""))); }
 catch {return res.sendStatus(401);}
 try{
  const {action,week}=req.body||{};
  if(action==="claim"){
   if(!Number.isSafeInteger(week) || week<1 || week>=Date.now()) return res.sendStatus(400);
   await service.claim(uid,week);
  } else if(action!=="read" && action!=="check") return res.sendStatus(400);
  res.json(await service.read(uid,Date.now(),action!=="check"));
 }catch(err){console.error("League request failed",err.message);res.sendStatus(503);}
});
