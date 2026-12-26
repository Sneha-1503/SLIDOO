"use strict";
const WEEK = 604800000;
const monday = ms => Math.floor((ms-345600000)/WEEK)*WEEK + 345600000;
const table = [
 [150,120,100,75,50,30,20,10],
 [200,150,120,100,75,50,30,15],
 [250,200,150,125,100,75,50,25],
 [300,250,200,150,125,100,75,40],
 [400,300,250,200,150,125,100,50],
 [500,400,300,250,200,150,125,75]
];
function prize(tier, rank) {
 const col = [1,2,3,5,10,20,25,30].findIndex(end=>rank<=end);
 if (!table[tier] || rank<1 || col<0) throw Error("Invalid placement");
 return {coins:table[tier][col], swap:rank===1?1:0,
  hint:rank<=2?2:rank<=5?1:0, undo:rank<=3?2:rank<=10?1:0};
}
function standings(entries,tier) {
 const n=entries.length;
 const zone=n<2?0:Math.max(1,Math.round(n/6));
 const up=tier===5?0:zone, down=tier===0?0:zone;
 return [...entries].sort((a,b)=>b.lp-a.lp || b.stars-a.stars || a.moves-b.moves ||
  a.millis-b.millis || a.achievedAt.seconds-b.achievedAt.seconds ||
  a.achievedAt.nanoseconds-b.achievedAt.nanoseconds || (a.uid<b.uid?-1:a.uid>b.uid?1:0))
 .map((p,i)=>{
  const rank=i+1, eligible=p.solved>=3;
  const change=i<up?1:i>=n-down?-1:0;
  return {...p,rank,zone:change,next:tier+(eligible?change:Math.min(change,0)),
   eligible,...(eligible?prize(tier,rank):{coins:0,swap:0,hint:0,undo:0})};
 });
}
module.exports={WEEK,monday,prize,standings,table};
